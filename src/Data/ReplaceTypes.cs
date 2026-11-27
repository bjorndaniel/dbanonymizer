namespace DBAnonymizer;

/// <summary>The kinds of value the anonymizer can generate.</summary>
public static class ReplaceTypes
{
    public const string Email = "Email";
    public const string FirstAndLastName = "First and last name";
    public const string FirstName = "First name";
    public const string LastName = "Last name";
    public const string PersonalNumber = "Personal number (yyyymmdd-xxxx)";
    public const string PhoneNumber = "Phonenumber";
    public const string Username = "Username";
    public const string FirstDotLast = "Firstname.Lastname";

    public static IReadOnlyList<string> All { get; } = new[]
    {
        Email,
        FirstAndLastName,
        FirstName,
        LastName,
        PersonalNumber,
        PhoneNumber,
        Username,
        FirstDotLast
    };

    public static bool IsKnown(string replaceType) => All.Contains(replaceType);

    /// <summary>Returns the value of the given replace type for a fake person, or null for an unknown type.</summary>
    public static string? GetValue(string replaceType, FakePerson person) => replaceType switch
    {
        Email => person.Email,
        FirstName => person.FirstName,
        LastName => person.LastName,
        FirstAndLastName => $"{person.FirstName} {person.LastName}",
        Username => person.Username,
        PhoneNumber => person.Phone,
        PersonalNumber => person.PersonalNumber,
        FirstDotLast => $"{person.FirstName}.{person.LastName}",
        _ => null
    };
}
