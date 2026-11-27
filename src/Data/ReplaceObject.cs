namespace DBAnonymizer;

public class ReplaceObject
{
    /// <summary>The table as "schema.table".</summary>
    public string TableName { get; set; } = "";
    public string ColumnName { get; set; } = "";
    public string ReplaceType { get; set; } = "";

    /// <summary>
    /// When false (the default), rows where the column is NULL or empty keep that value.
    /// When true, they get a generated value as well.
    /// </summary>
    public bool ReplaceEmptyValues { get; set; }

    public List<ItemToKeep> ValuesToKeep { get; set; } = new();

    public string SchemaName => SqlHelper.SplitTableName(TableName).Schema;
    public string TableNameWithoutSchema => SqlHelper.SplitTableName(TableName).Table;
    public string TableNameToSql() => SqlHelper.QuoteTableName(TableName);
    public string ColumnNameToSql() => SqlHelper.QuoteName(ColumnName);
}

public static class SqlHelper
{
    /// <summary>Wraps an identifier in brackets, escaping any closing brackets.</summary>
    public static string QuoteName(string identifier) => $"[{identifier.Replace("]", "]]")}]";

    /// <summary>Wraps a value in a Unicode string literal (N'...'), escaping any single quotes.</summary>
    public static string QuoteString(string value) => $"N'{value.Replace("'", "''")}'";

    /// <summary>
    /// Splits "schema.table" at the first dot, so table names that contain dots still work.
    /// A name without a schema is assumed to be in dbo.
    /// </summary>
    public static (string Schema, string Table) SplitTableName(string tableName)
    {
        var dot = tableName.IndexOf('.');
        return dot < 0 ? ("dbo", tableName) : (tableName[..dot], tableName[(dot + 1)..]);
    }

    /// <summary>Quotes "schema.table" as [schema].[table].</summary>
    public static string QuoteTableName(string tableName)
    {
        var (schema, table) = SplitTableName(tableName);
        return $"{QuoteName(schema)}.{QuoteName(table)}";
    }
}

public class ItemToKeep
{
    public string Value { get; set; } = "";
}
