namespace DBAnonymizer.Tests;

public class SqlHelperTests
{
    [Theory]
    [InlineData("Customers", "[Customers]")]
    [InlineData("Odd]Name", "[Odd]]Name]")]
    public void QuoteName_escapes_closing_brackets(string input, string expected) =>
        Assert.Equal(expected, SqlHelper.QuoteName(input));

    [Theory]
    [InlineData("O'Brien", "N'O''Brien'")]
    [InlineData("Åsa", "N'Åsa'")]
    public void QuoteString_returns_an_escaped_unicode_literal(string input, string expected) =>
        Assert.Equal(expected, SqlHelper.QuoteString(input));

    [Theory]
    [InlineData("dbo.Customers", "dbo", "Customers")]
    [InlineData("sales.Order.Lines", "sales", "Order.Lines")]
    [InlineData("Customers", "dbo", "Customers")]
    public void SplitTableName_splits_at_the_first_dot(string input, string schema, string table) =>
        Assert.Equal((schema, table), SqlHelper.SplitTableName(input));

    [Fact]
    public void QuoteTableName_quotes_schema_and_table() =>
        Assert.Equal("[sales].[Order.Lines]", SqlHelper.QuoteTableName("sales.Order.Lines"));

    [Theory]
    [InlineData("nvarchar", 50, false, true, "nvarchar(50)")]
    [InlineData("varchar", -1, false, true, "varchar(max)")]
    [InlineData("ntext", 1073741823, false, true, "ntext")]
    [InlineData("int", null, false, false, "int")]
    [InlineData("nvarchar", 10, true, true, "nvarchar(10)")]
    public void ColumnInfo_describes_the_column(string type, int? length, bool computed, bool isText, string display)
    {
        var column = new ColumnInfo("C", type, length, computed);
        Assert.Equal(isText, column.IsText);
        Assert.Equal(display, column.DisplayType);
    }
}
