namespace DBAnonymizer.Tests;

public class ReplacePlannerTests
{
    private static readonly Dictionary<string, IReadOnlyList<ColumnInfo>> Schema = new()
    {
        ["dbo.Customers"] = new[]
        {
            new ColumnInfo("Id", "int", null),
            new ColumnInfo("FirstName", "nvarchar", 50),
            new ColumnInfo("LastName", "nvarchar", 50),
            new ColumnInfo("Email", "varchar", 100),
            new ColumnInfo("Alias", "nvarchar", 50),
            new ColumnInfo("Short", "varchar", 5),
            new ColumnInfo("FullName", "nvarchar", 101, IsComputed: true),
            new ColumnInfo("Notes", "ntext", 1073741823)
        },
        ["sales.Orders"] = new[]
        {
            new ColumnInfo("ContactEmail", "nvarchar", -1)
        }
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
    }

    [Fact]
    public void Table_and_column_names_are_matched_case_insensitively()
    {
        var plan = ReplacePlanner.CreatePlans(new[] { Replace("DBO.customers", "firstname", ReplaceTypes.FirstName) }, Schema).Plans.Single();
        Assert.Equal("FirstName", plan.Columns.Single().Column.Name);
    }

    [Theory]
    [InlineData("dbo.Missing", "FirstName", ReplaceTypes.FirstName, "the table was not found")]
    [InlineData("dbo.Customers", "Missing", ReplaceTypes.FirstName, "the column was not found")]
    [InlineData("dbo.Customers", "Id", ReplaceTypes.FirstName, "only text columns can be anonymized")]
    [InlineData("dbo.Customers", "FullName", ReplaceTypes.FirstAndLastName, "computed columns cannot be updated")]
    [InlineData("dbo.Customers", "FirstName", "Shoe size", "unknown replace type")]
    public void Entries_that_cannot_run_are_skipped_with_a_warning(string table, string column, string type, string warning)
    {
        var result = ReplacePlanner.CreatePlans(new[]
        {
            Replace(table, column, type),
            Replace("sales.Orders", "ContactEmail", ReplaceTypes.Email)
        }, Schema);

        Assert.Contains(result.Warnings, w => w.Contains(warning));
        Assert.Equal("sales.Orders", result.Plans.Single().TableName);
    }

    [Fact]
    public void Duplicate_entries_are_skipped()
    {
        var result = ReplacePlanner.CreatePlans(new[]
        {
            Replace("dbo.Customers", "Email", ReplaceTypes.Email),
            Replace("dbo.Customers", "email", ReplaceTypes.Username)
        }, Schema);

        Assert.Single(result.Plans.Single().Columns);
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
    public void Nothing_to_plan_when_everything_is_skipped()
    {
        var result = ReplacePlanner.CreatePlans(new[] { Replace("dbo.Customers", "Id", ReplaceTypes.Email) }, Schema);
        Assert.Empty(result.Plans);
        Assert.Single(result.Warnings);
    }
}
