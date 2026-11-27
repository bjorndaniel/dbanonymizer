namespace DBAnonymizer.Tests;

public class ReplacePlannerTests
{
    private static readonly ColumnInfo[] CustomerColumns =
    {
        new("Id", "int", null),
        new("FirstName", "nvarchar", 50),
        new("LastName", "nvarchar", 50),
        new("Email", "varchar", 100),
        new("Alias", "nvarchar", 50),
        new("Short", "varchar", 5),
        new("FullName", "nvarchar", 101, IsComputed: true),
        new("Notes", "ntext", 1073741823)
    };

    private static readonly Dictionary<string, TableSchema> Schema = new()
    {
        ["dbo.Customers"] = new TableSchema(CustomerColumns),
        ["sales.Orders"] = new TableSchema(new[] { new ColumnInfo("ContactEmail", "nvarchar", -1) })
    };

    private static ReplaceObject Replace(string table, string column, string type, params string[] keep) => new()
    {
        TableName = table,
        ColumnName = column,
        ReplaceType = type,
        ValuesToKeep = keep.Select(x => new ItemToKeep { Value = x }).ToList()
    };

    [Fact]
    public void Groups_columns_by_table()
    {
        var result = ReplacePlanner.CreatePlans(new[]
        {
            Replace("dbo.Customers", "FirstName", ReplaceTypes.FirstName),
            Replace("sales.Orders", "ContactEmail", ReplaceTypes.Email),
            Replace("dbo.Customers", "Email", ReplaceTypes.Email)
        }, Schema);

        Assert.Empty(result.Skipped);
        Assert.Empty(result.Warnings);
        Assert.Collection(result.Plans,
            p =>
            {
                Assert.Equal("dbo.Customers", p.TableName);
                Assert.Equal(new[] { "FirstName", "Email" }, p.Columns.Select(c => c.Column.Name));
            },
            p => Assert.Equal("sales.Orders", p.TableName));
    }

    [Fact]
    public void Columns_with_the_same_replace_type_share_a_fake_column()
    {
        var plan = ReplacePlanner.CreatePlans(new[]
        {
            Replace("dbo.Customers", "FirstName", ReplaceTypes.FirstName),
            Replace("dbo.Customers", "Alias", ReplaceTypes.FirstName),
            Replace("dbo.Customers", "Email", ReplaceTypes.Email)
        }, Schema).Plans.Single();

        Assert.Equal(new[] { new FakeColumn("v0", ReplaceTypes.FirstName), new FakeColumn("v1", ReplaceTypes.Email) }, plan.FakeColumns);
        Assert.Equal(new[] { "v0", "v0", "v1" }, plan.Columns.Select(c => c.FakeColumn));
        Assert.False(plan.NeedsPersonalNumbers);
    }

    [Fact]
    public void Tables_that_differ_only_in_case_are_different_tables()
    {
        var schema = new Dictionary<string, TableSchema>
        {
            ["dbo.Users"] = new TableSchema(new[] { new ColumnInfo("Email", "nvarchar", 100) }),
            ["dbo.users"] = new TableSchema(new[] { new ColumnInfo("Email", "nvarchar", 100) })
        };

        var result = ReplacePlanner.CreatePlans(new[]
        {
            Replace("dbo.Users", "Email", ReplaceTypes.Email),
            Replace("dbo.users", "Email", ReplaceTypes.Email)
        }, schema);

        Assert.Empty(result.Skipped);
        Assert.Empty(result.Warnings);
        Assert.Equal(new[] { "dbo.Users", "dbo.users" }, result.Plans.Select(p => p.TableName));
    }

    [Fact]
    public void Columns_that_differ_only_in_case_are_matched_exactly()
    {
        var schema = new Dictionary<string, TableSchema>
        {
            ["dbo.T"] = new TableSchema(new[] { new ColumnInfo("Email", "nvarchar", 100), new ColumnInfo("email", "nvarchar", 100) })
        };

        var result = ReplacePlanner.CreatePlans(new[]
        {
            Replace("dbo.T", "email", ReplaceTypes.Email),
            Replace("dbo.T", "Email", ReplaceTypes.Email),
            Replace("dbo.T", "EMAIL", ReplaceTypes.Email)
        }, schema);

        Assert.Equal(new[] { "email", "Email" }, result.Plans.Single().Columns.Select(c => c.Column.Name));
        // "EMAIL" matches two columns when case is ignored, so it can't be resolved.
        Assert.Equal("the column was not found.", result.Skipped.Single().Reason);
    }

    [Fact]
    public void A_column_with_other_casing_is_found_when_the_match_is_unique()
    {
        var plan = ReplacePlanner.CreatePlans(new[] { Replace("dbo.Customers", "firstname", ReplaceTypes.FirstName) }, Schema).Plans.Single();
        Assert.Equal("FirstName", plan.Columns.Single().Column.Name);
    }

    [Theory]
    [InlineData("dbo.Missing", "FirstName", ReplaceTypes.FirstName, "the table was not found")]
    [InlineData("dbo.Customers", "Missing", ReplaceTypes.FirstName, "the column was not found")]
    [InlineData("dbo.Customers", "Id", ReplaceTypes.FirstName, "only text columns can be anonymized")]
    [InlineData("dbo.Customers", "FullName", ReplaceTypes.FirstAndLastName, "computed columns cannot be updated")]
    [InlineData("dbo.Customers", "FirstName", "Shoe size", "unknown replace type")]
    public void Entries_that_cannot_run_are_skipped(string table, string column, string type, string reason)
    {
        var entry = Replace(table, column, type);
        var result = ReplacePlanner.CreatePlans(new[] { entry, Replace("sales.Orders", "ContactEmail", ReplaceTypes.Email) }, Schema);

        var skipped = result.Skipped.Single();
        Assert.Same(entry, skipped.Entry);
        Assert.Contains(reason, skipped.Reason);
        Assert.Equal($"Skipping {table}.{column}: {skipped.Reason}", skipped.Message);
        Assert.Equal("sales.Orders", result.Plans.Single().TableName);
    }

    [Theory]
    [InlineData(true, false, "row-level security")]
    [InlineData(false, true, "memory-optimized")]
    public void Tables_the_update_cannot_fully_reach_are_skipped(bool rowLevelSecurity, bool memoryOptimized, string reason)
    {
        var schema = new Dictionary<string, TableSchema>
        {
            ["dbo.T"] = new TableSchema(new[] { new ColumnInfo("Name", "nvarchar", 50), new ColumnInfo("Email", "nvarchar", 50) },
                HasRowLevelSecurity: rowLevelSecurity, IsMemoryOptimized: memoryOptimized)
        };

        var result = ReplacePlanner.CreatePlans(new[]
        {
            Replace("dbo.T", "Name", ReplaceTypes.FirstName),
            Replace("dbo.T", "Email", ReplaceTypes.Email)
        }, schema);

        Assert.Empty(result.Plans);
        Assert.Equal(2, result.Skipped.Count);
        Assert.All(result.Skipped, s => Assert.Contains(reason, s.Reason));
    }

    [Fact]
    public void Warns_about_places_where_old_values_survive()
    {
        var schema = new Dictionary<string, TableSchema>
        {
            ["dbo.T"] = new TableSchema(new[] { new ColumnInfo("Name", "nvarchar", 50) }, IsTemporal: true, IsTrackedByCdc: true, EnabledTriggers: 2)
        };

        var result = ReplacePlanner.CreatePlans(new[] { Replace("dbo.T", "Name", ReplaceTypes.FirstName) }, schema);

        Assert.Single(result.Plans);
        Assert.Contains(result.Warnings, w => w.Contains("history table"));
        Assert.Contains(result.Warnings, w => w.Contains("change data capture"));
        Assert.Contains(result.Warnings, w => w.Contains("2 enabled trigger(s)"));
    }

    [Fact]
    public void Duplicate_entries_run_once_with_a_warning()
    {
        var result = ReplacePlanner.CreatePlans(new[]
        {
            Replace("dbo.Customers", "Email", ReplaceTypes.Email),
            Replace("dbo.Customers", "Email", ReplaceTypes.Username)
        }, Schema);

        var column = result.Plans.Single().Columns.Single();
        Assert.Equal(ReplaceTypes.Email, column.ReplaceType);
        Assert.Empty(result.Skipped);
        Assert.Contains(result.Warnings, w => w.Contains("more than once"));
    }

    [Fact]
    public void Warns_when_values_will_be_cut_off()
    {
        var result = ReplacePlanner.CreatePlans(new[] { Replace("dbo.Customers", "Short", ReplaceTypes.Email) }, Schema);
        Assert.Contains(result.Warnings, w => w.Contains("cut off"));
        Assert.Single(result.Plans);
    }

    [Fact]
    public void No_length_warning_for_max_columns()
    {
        var result = ReplacePlanner.CreatePlans(new[] { Replace("sales.Orders", "ContactEmail", ReplaceTypes.Email) }, Schema);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Values_to_keep_drop_empty_and_duplicate_entries()
    {
        var plan = ReplacePlanner.CreatePlans(new[] { Replace("dbo.Customers", "Email", ReplaceTypes.Email, "a@b.se", "", "a@b.se", "c@d.se") }, Schema).Plans.Single();
        Assert.Equal(new[] { "a@b.se", "c@d.se" }, plan.Columns.Single().ValuesToKeep);
    }

    [Fact]
    public void Plan_knows_when_it_needs_personal_numbers()
    {
        var schema = new Dictionary<string, TableSchema> { ["dbo.T"] = new TableSchema(new[] { new ColumnInfo("Pnr", "char", 13) }) };
        var plan = ReplacePlanner.CreatePlans(new[] { Replace("dbo.T", "Pnr", ReplaceTypes.PersonalNumber) }, schema).Plans.Single();
        Assert.True(plan.NeedsPersonalNumbers);
    }
}
