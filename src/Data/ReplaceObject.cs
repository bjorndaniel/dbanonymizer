namespace DBAnonymizer;

public class ReplaceObject
{
    public string TableName { get; set; } = "";
    public string ColumnName { get; set; } = "";
    public string ReplaceType { get; set; } = "";
    public string TableNameToSql() => string.Join(".", TableName.Split(".").Select(SqlHelper.QuoteName));
    public string ColumnNameToSql() => SqlHelper.QuoteName(ColumnName);
    public string SchemaName => TableName.Contains('.') ? TableName.Split(".").First() : "dbo";
    public string TableNameWithoutSchema => TableName.Split(".").Last();
    public List<ItemToKeep> ValuesToKeep { get; set; } = new();
}

public static class SqlHelper
{
    /// <summary>Wraps an identifier in brackets, escaping any closing brackets.</summary>
    public static string QuoteName(string identifier) => $"[{identifier.Replace("]", "]]")}]";

    /// <summary>Wraps a value in single quotes, escaping any single quotes.</summary>
    public static string QuoteString(string value) => $"'{value.Replace("'", "''")}'";
}

public class ItemToKeep
{
    public string Value { get; set; } = "";
}