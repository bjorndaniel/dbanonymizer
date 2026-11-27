namespace DBAnonymizer;

/// <summary>A column of the temporary table that holds the generated values for a table.</summary>
public sealed record FakeColumn(string Name, string ReplaceType);

/// <summary>One column to anonymize, checked against the database schema.</summary>
public sealed record ColumnReplacement(
    ColumnInfo Column,
    string ReplaceType,
    string FakeColumn,
    IReadOnlyList<string> ValuesToKeep,
    bool ReplaceEmptyValues);

/// <summary>Everything that is anonymized in one table, done with one UPDATE statement.</summary>
public sealed record TablePlan(
    string TableName,
    IReadOnlyList<FakeColumn> FakeColumns,
    IReadOnlyList<ColumnReplacement> Columns);

public sealed record ReplacePlanResult(IReadOnlyList<TablePlan> Plans, IReadOnlyList<string> Warnings);

public static class ReplacePlanner
{
    /// <summary>
    /// Checks the replace list against the schema and groups it by table. Entries that
    /// cannot be run (unknown table or column, non-text or computed column, unknown
    /// replace type, duplicates) are left out with a warning.
    /// </summary>
    /// <param name="columnsByTable">The columns of each table in the replace list, keyed by "schema.table".</param>
    public static ReplacePlanResult CreatePlans(
        IEnumerable<ReplaceObject> replaceObjects,
        IReadOnlyDictionary<string, IReadOnlyList<ColumnInfo>> columnsByTable)
    {
        var warnings = new List<string>();
        var plans = new List<TablePlan>();
        var lookup = new Dictionary<string, IReadOnlyList<ColumnInfo>>(columnsByTable, StringComparer.OrdinalIgnoreCase);

        foreach (var group in replaceObjects.GroupBy(x => x.TableName, StringComparer.OrdinalIgnoreCase))
        {
            if (!lookup.TryGetValue(group.Key, out var tableColumns) || tableColumns.Count == 0)
            {
                warnings.Add($"Skipping {group.Key}: the table was not found.");
                continue;
            }

            var fakeColumns = new List<FakeColumn>();
            var replacements = new List<ColumnReplacement>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var replacer in group)
            {
                var name = $"{group.Key}.{replacer.ColumnName}";
                var column = tableColumns.FirstOrDefault(c => string.Equals(c.Name, replacer.ColumnName, StringComparison.OrdinalIgnoreCase));
                if (column == null)
                {
                    warnings.Add($"Skipping {name}: the column was not found.");
                    continue;
                }
                if (!ReplaceTypes.IsKnown(replacer.ReplaceType))
                {
                    warnings.Add($"Skipping {name}: unknown replace type '{replacer.ReplaceType}'.");
                    continue;
                }
                if (column.IsComputed)
                {
                    warnings.Add($"Skipping {name}: computed columns cannot be updated.");
                    continue;
                }
                if (!column.IsText)
                {
                    warnings.Add($"Skipping {name}: it is a {column.DisplayType} column, only text columns can be anonymized.");
                    continue;
                }
                if (!seen.Add(column.Name))
                {
                    warnings.Add($"Skipping {name}: it is in the replace list more than once.");
                    continue;
                }
                if (column.MaxLength is > 0 and var length && length < RecommendedLength(replacer.ReplaceType))
                {
                    warnings.Add($"{name} is {column.DisplayType}: generated values longer than {length} characters are cut off.");
                }

                // Columns with the same replace type share a generated column, and all
                // columns in a row come from the same fake person.
                var fakeColumn = fakeColumns.FirstOrDefault(f => f.ReplaceType == replacer.ReplaceType);
                if (fakeColumn == null)
                {
                    fakeColumn = new FakeColumn($"v{fakeColumns.Count}", replacer.ReplaceType);
                    fakeColumns.Add(fakeColumn);
                }

                var keep = replacer.ValuesToKeep
                    .Select(x => x.Value)
                    .Where(x => !string.IsNullOrEmpty(x))
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
                replacements.Add(new ColumnReplacement(column, replacer.ReplaceType, fakeColumn.Name, keep, replacer.ReplaceEmptyValues));
            }

            if (replacements.Count > 0)
            {
                plans.Add(new TablePlan(group.Key, fakeColumns, replacements));
            }
        }
        return new ReplacePlanResult(plans, warnings);
    }

    /// <summary>The length a column needs so that values of the type are (almost) never cut off.</summary>
    public static int RecommendedLength(string replaceType) => replaceType switch
    {
        ReplaceTypes.PersonalNumber => 13,
        ReplaceTypes.PhoneNumber => 20,
        ReplaceTypes.FirstName or ReplaceTypes.LastName => 30,
        _ => 50
    };
}

public static class ReplaceSqlBuilder
{
    public const string FakeTable = "#anonymizer_fake";
    private const string RowNumberColumn = "__anonymizer_rn";

    /// <summary>
    /// Locks the table until the transaction ends and counts its rows, so no rows can be
    /// added between generating the values and running the update.
    /// </summary>
    public static string LockAndCount(TablePlan plan) =>
        $"SELECT COUNT_BIG(*) FROM {SqlHelper.QuoteTableName(plan.TableName)} WITH (TABLOCKX, HOLDLOCK);";

    public static string CreateFakeTable(TablePlan plan) =>
        $"CREATE TABLE {FakeTable} ([rn] bigint NOT NULL PRIMARY KEY, " +
        string.Join(", ", plan.FakeColumns.Select(c => $"{SqlHelper.QuoteName(c.Name)} nvarchar(4000) NOT NULL")) +
        ");";

    public static string DropFakeTable() =>
        $"IF OBJECT_ID('tempdb..{FakeTable}') IS NOT NULL DROP TABLE {FakeTable};";

    /// <summary>
    /// One set-based UPDATE for the whole table. Rows are numbered with ROW_NUMBER() and
    /// joined to the generated values by number, so the table needs no primary key.
    /// </summary>
    public static string BuildUpdate(TablePlan plan)
    {
        var columns = string.Join(", ", plan.Columns.Select(c => SqlHelper.QuoteName(c.Column.Name)));
        var assignments = string.Join(",\n    ", plan.Columns.Select(c => $"{SqlHelper.QuoteName(c.Column.Name)} = {BuildValueExpression(c)}"));
        return $"""
            WITH [target] AS (
                SELECT {columns}, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS [{RowNumberColumn}]
                FROM {SqlHelper.QuoteTableName(plan.TableName)}
            )
            UPDATE [target]
            SET {assignments}
            FROM [target]
            INNER JOIN {FakeTable} AS [fake] ON [fake].[rn] = [target].[{RowNumberColumn}];
            """;
    }

    /// <summary>The new value of a column: the generated value, unless the row should keep its current value.</summary>
    public static string BuildValueExpression(ColumnReplacement replacement)
    {
        var column = $"[target].{SqlHelper.QuoteName(replacement.Column.Name)}";
        var comparable = replacement.Column.IsLegacyText ? $"CAST({column} AS nvarchar(max))" : column;

        var keepConditions = new List<string>();
        if (!replacement.ReplaceEmptyValues)
        {
            keepConditions.Add($"{column} IS NULL");
            // = ignores trailing spaces, so this also matches values that are only whitespace.
            keepConditions.Add($"{comparable} = N''");
        }
        if (replacement.ValuesToKeep.Count > 0)
        {
            keepConditions.Add($"{comparable} IN ({string.Join(", ", replacement.ValuesToKeep.Select(SqlHelper.QuoteString))})");
        }

        var fake = $"[fake].{SqlHelper.QuoteName(replacement.FakeColumn)}";
        var value = replacement.Column.MaxLength is > 0 and <= 8000
            ? $"LEFT({fake}, {replacement.Column.MaxLength})"
            : fake;

        return keepConditions.Count == 0
            ? value
            : $"CASE WHEN {string.Join(" OR ", keepConditions)} THEN {column} ELSE {value} END";
    }
}
