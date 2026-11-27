namespace DBAnonymizer.Tests;

public class ReplaceSqlBuilderTests
{
    private static ColumnReplacement Column(string name, string type = "nvarchar", int? maxLength = 100, bool replaceEmpty = false, params string[] keep) =>
        new(new ColumnInfo(name, type, maxLength), ReplaceTypes.Email, "v0", keep, replaceEmpty);

    [Fact]
    public void Keeps_null_and_empty_values_by_default()
    {
        Assert.Equal(
            "CASE WHEN [target].[Email] IS NULL OR [target].[Email] = N'' THEN [target].[Email] ELSE LEFT([fake].[v0], 100) END",
            ReplaceSqlBuilder.BuildValueExpression(Column("Email")));
    }

    [Fact]
    public void Replaces_everything_when_empty_values_are_filled_and_nothing_is_kept()
    {
        Assert.Equal("[fake].[v0]", ReplaceSqlBuilder.BuildValueExpression(Column("Email", maxLength: -1, replaceEmpty: true)));
    }

    [Fact]
    public void Values_to_keep_are_unicode_literals_with_escaped_quotes()
    {
        Assert.Equal(
            "CASE WHEN [target].[Email] IN (N'admin@corp.se', N'o''brien@corp.se') THEN [target].[Email] ELSE LEFT([fake].[v0], 100) END",
            ReplaceSqlBuilder.BuildValueExpression(Column("Email", replaceEmpty: true, keep: new[] { "admin@corp.se", "o'brien@corp.se" })));
    }

    [Fact]
    public void Legacy_text_columns_are_cast_before_comparing_and_not_truncated()
    {
        Assert.Equal(
            "CASE WHEN [target].[Notes] IS NULL OR CAST([target].[Notes] AS nvarchar(max)) = N'' OR CAST([target].[Notes] AS nvarchar(max)) IN (N'x') THEN [target].[Notes] ELSE [fake].[v0] END",
            ReplaceSqlBuilder.BuildValueExpression(Column("Notes", "ntext", 1073741823, keep: "x")));
    }

    [Fact]
    public void Column_names_are_quoted()
    {
        Assert.Contains("[target].[Odd]]Name]", ReplaceSqlBuilder.BuildValueExpression(Column("Odd]Name")));
    }

    [Fact]
    public void Update_numbers_rows_and_joins_the_fake_table()
    {
        var plan = new TablePlan("sales.Order Lines",
            new[] { new FakeColumn("v0", ReplaceTypes.Email) },
            new[] { Column("Email", replaceEmpty: true, maxLength: -1), Column("Backup", replaceEmpty: true, maxLength: -1) });

        var sql = ReplaceSqlBuilder.BuildUpdate(plan);

        Assert.Contains("SELECT [Email], [Backup], ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS [__anonymizer_rn]", sql);
        Assert.Contains("FROM [sales].[Order Lines]", sql);
        Assert.Contains("[Email] = [fake].[v0]", sql);
        Assert.Contains("[Backup] = [fake].[v0]", sql);
        Assert.Contains("INNER JOIN #anonymizer_fake AS [fake] ON [fake].[rn] = [target].[__anonymizer_rn]", sql);
    }

    [Fact]
    public void Fake_table_has_a_row_number_and_one_column_per_fake_column()
    {
        var plan = new TablePlan("dbo.T",
            new[] { new FakeColumn("v0", ReplaceTypes.Email), new FakeColumn("v1", ReplaceTypes.FirstName) },
            Array.Empty<ColumnReplacement>());

        Assert.Equal(
            "CREATE TABLE #anonymizer_fake ([rn] bigint NOT NULL PRIMARY KEY, [v0] nvarchar(4000) NOT NULL, [v1] nvarchar(4000) NOT NULL);",
            ReplaceSqlBuilder.CreateFakeTable(plan));
        Assert.Equal("SELECT COUNT_BIG(*) FROM [dbo].[T] WITH (TABLOCKX, HOLDLOCK);", ReplaceSqlBuilder.LockAndCount(plan));
    }

    [Fact]
    public void Fake_rows_hold_values_from_one_person_per_row()
    {
        var plan = new TablePlan("dbo.T",
            new[] { new FakeColumn("v0", ReplaceTypes.FirstName), new FakeColumn("v1", ReplaceTypes.Email) },
            Array.Empty<ColumnReplacement>());
        var people = new FakePersonGenerator(seed: 7).Generate(3).ToList();

        using var rows = AnonymizerService.CreateFakeRows(plan, people, firstRowNumber: 11);

        Assert.Equal(new[] { "rn", "v0", "v1" }, rows.Columns.Cast<System.Data.DataColumn>().Select(c => c.ColumnName));
        for (var i = 0; i < people.Count; i++)
        {
            Assert.Equal(11L + i, rows.Rows[i]["rn"]);
            Assert.Equal(people[i].FirstName, rows.Rows[i]["v0"]);
            Assert.Equal(people[i].Email, rows.Rows[i]["v1"]);
        }
    }
}
