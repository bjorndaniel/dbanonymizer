namespace DBAnonymizer;

/// <summary>A column as described by INFORMATION_SCHEMA.COLUMNS.</summary>
/// <param name="MaxLength">CHARACTER_MAXIMUM_LENGTH: the length in characters, -1 for (max), null for non-text types.</param>
public sealed record ColumnInfo(string Name, string DataType, int? MaxLength, bool IsComputed = false)
{
    private static readonly HashSet<string> TextTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "char", "varchar", "nchar", "nvarchar", "text", "ntext", "sysname"
    };

    private static readonly HashSet<string> LegacyTextTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "text", "ntext"
    };

    /// <summary>Only text columns can hold the generated values.</summary>
    public bool IsText => TextTypes.Contains(DataType);

    /// <summary>text/ntext cannot be compared with = or IN, so they must be cast first.</summary>
    public bool IsLegacyText => LegacyTextTypes.Contains(DataType);

    public string DisplayType => MaxLength switch
    {
        null => DataType,
        -1 => $"{DataType}(max)",
        _ when IsLegacyText => DataType,
        _ => $"{DataType}({MaxLength})"
    };
}
