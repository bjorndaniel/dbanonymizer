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
/// <param name="QuotedTableName">The exact [schema].[table] from the database. When null, it is made from <paramref name="TableName"/>.</param>
public sealed record TablePlan(
    string TableName,
    IReadOnlyList<FakeColumn> FakeColumns,
    IReadOnlyList<ColumnReplacement> Columns,
    string? QuotedTableName = null)
{
    public string SqlName => QuotedTableName ?? SqlHelper.QuoteTableName(TableName);

    public bool NeedsPersonalNumbers => FakeColumns.Any(c => c.ReplaceType == ReplaceTypes.PersonalNumber);
}

/// <summary>What the database says about a table in the replace list.</summary>
/// <param name="Columns">Empty when the table was not found.</param>
public sealed record TableSchema(
    IReadOnlyList<ColumnInfo> Columns,
    bool HasRowLevelSecurity = false,
    bool IsMemoryOptimized = false,
    bool IsTemporal = false,
    bool IsTrackedByCdc = false,
    int EnabledTriggers = 0,
    string? SqlName = null,
    bool IsAmbiguous = false)
{
    public static TableSchema NotFound { get; } = new(Array.Empty<ColumnInfo>());

    /// <summary>The name matches more than one table, e.g. schema "a" table "b.c" and schema "a.b" table "c".</summary>
    public static TableSchema Ambiguous { get; } = new(Array.Empty<ColumnInfo>(), IsAmbiguous: true);
}

/// <summary>An entry in the replace list that will not be run, so its real data stays.</summary>
public sealed record SkippedEntry(ReplaceObject Entry, string Reason)
{
    public string Message => $"Skipping {Entry.TableName}.{Entry.ColumnName}: {Reason}";
}

/// <param name="Skipped">Entries that cannot be run. Their data would be left as it is.</param>
/// <param name="Warnings">Things worth knowing that don't stop an entry from running.</param>
public sealed record ReplacePlanResult(
    IReadOnlyList<TablePlan> Plans,
    IReadOnlyList<SkippedEntry> Skipped,
    IReadOnlyList<string> Warnings);

public static class ReplacePlanner
{
    /// <summary>
    /// Checks the replace list against the schema and groups it by table. Entries that
    /// cannot be run (unknown table or column, non-text or computed column, unknown
    /// replace type, tables the update can't fully reach) are returned as skipped.
    /// </summary>
    /// <param name="schemaByTable">The schema of each table in the replace list, keyed by "schema.table" exactly as in the list.</param>
    public static ReplacePlanResult CreatePlans(
        IEnumerable<ReplaceObject> replaceObjects,
        IReadOnlyDictionary<string, TableSchema> schemaByTable)
    {
        var skipped = new List<SkippedEntry>();
        var warnings = new List<string>();
        var plans = new List<TablePlan>();

        // Names are compared exactly: in a case-sensitive database, dbo.Users and dbo.users
        // are two different tables.
        foreach (var group in replaceObjects.GroupBy(x => x.TableName, StringComparer.Ordinal))
        {
            var table = schemaByTable.TryGetValue(group.Key, out var found) ? found : TableSchema.NotFound;
            var tableProblem =
                table.IsAmbiguous ? "the name matches more than one table (the schema or table name contains a dot). Rename one of them." :
                table.Columns.Count == 0 ? "the table was not found." :
                table.HasRowLevelSecurity ? "the table has a row-level security policy, which can hide rows from the update." :
                table.IsMemoryOptimized ? "memory-optimized tables are not supported." :
                null;
            if (tableProblem != null)
            {
                skipped.AddRange(group.Select(x => new SkippedEntry(x, tableProblem)));
                continue;
            }

            var fakeColumns = new List<FakeColumn>();
            var replacements = new List<ColumnReplacement>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var replacer in group)
            {
                var name = $"{group.Key}.{replacer.ColumnName}";
                var column = FindColumn(table.Columns, replacer.ColumnName);
                var problem =
                    column == null ? "the column was not found." :
                    !ReplaceTypes.IsKnown(replacer.ReplaceType) ? $"unknown replace type '{replacer.ReplaceType}'." :
                    column.IsComputed ? "computed columns cannot be updated." :
                    !column.IsText ? $"it is a {column.DisplayType} column, only text columns can be anonymized." :
                    null;
                if (problem != null)
                {
                    skipped.Add(new SkippedEntry(replacer, problem));
                    continue;
                }
                if (!seen.Add(column!.Name))
                {
                    // The column is still anonymized, by its first entry.
                    warnings.Add($"{name} is in the replace list more than once; only the first entry is used.");
                    continue;
                }
                if (column.MaxLength is > 0 and var length && length < ReplacePlanner.RecommendedLength(replacer.ReplaceType))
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
                plans.Add(new TablePlan(group.Key, fakeColumns, replacements, table.SqlName));
                if (table.IsTemporal)
                {
                    warnings.Add($"{group.Key} is a system-versioned (temporal) table: its history table keeps the old values. Clean it up separately.");
                }
                if (table.IsTrackedByCdc)
                {
                    warnings.Add($"{group.Key} is tracked by change data capture: the change tables keep the old values. Clean them up separately.");
                }
                if (table.EnabledTriggers > 0)
                {
                    warnings.Add($"{group.Key} has {table.EnabledTriggers} enabled trigger(s), which run for the update and may copy the old values, for example to an audit table.");
                }
            }
        }
        return new ReplacePlanResult(plans, skipped, warnings);
    }

    /// <summary>
    /// The exact name wins. Otherwise a single match that differs only in case is used, so
    /// configs saved with other casing still work in case-insensitive databases.
    /// </summary>
    private static ColumnInfo? FindColumn(IReadOnlyList<ColumnInfo> columns, string name)
    {
        var exact = columns.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.Ordinal));
        if (exact != null)
        {
            return exact;
        }
        var matches = columns.Where(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
        return matches.Count == 1 ? matches[0] : null;
    }

    /// <summary>The length a column needs so that values of the type are (almost) never cut off.</summary>
    public static int RecommendedLength(string replaceType) => replaceType switch
    {
        ReplaceTypes.PersonalNumber => 13,
        ReplaceTypes.PhoneNumber => 14,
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
        $"SELECT COUNT_BIG(*) FROM {plan.SqlName} WITH (TABLOCKX, HOLDLOCK);";

    /// <summary>Row count for the preview. No lock: nothing is changed yet.</summary>
    public static string Count(TablePlan plan) =>
        $"SELECT COUNT_BIG(*) FROM {plan.SqlName};";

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
                FROM {plan.SqlName}
            )
            UPDATE [target]
            SET {assignments}
            FROM [target]
            INNER JOIN {FakeTable} AS [fake] ON [fake].[rn] = [target].[{RowNumberColumn}];
            """;
    }

    /// <summary>
    /// The first current value of a column, for the preview. Only text columns are compared
    /// with '' (other types, such as image, can't be cast to text), and types the client can't
    /// read (spatial, hierarchyid) are converted on the server.
    /// </summary>
    public static string SelectExample(string quotedTableName, ColumnInfo column)
    {
        var name = SqlHelper.QuoteName(column.Name);
        var value = column.DataType.ToLowerInvariant() is "geography" or "geometry" or "hierarchyid" ? $"{name}.ToString()" : name;
        var notEmpty = column.IsText ? $" AND CAST({name} AS nvarchar(max)) <> N''" : "";
        return $"SELECT TOP 1 {value} FROM {quotedTableName} WHERE {name} IS NOT NULL{notEmpty};";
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
