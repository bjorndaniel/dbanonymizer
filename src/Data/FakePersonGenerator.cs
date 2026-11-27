namespace DBAnonymizer;

public sealed record FakePerson(
    string FirstName,
    string LastName,
    string Email,
    string Username,
    string Phone,
    string PersonalNumber);

/// <summary>
/// Generates fake people with Bogus. One instance is meant to be used for one
/// anonymization run: e-mail addresses and usernames are unique across everything a
/// single instance generates, and personal numbers are unique until the list of
/// test numbers runs out (see <see cref="TestPersonalNumbers"/>).
/// </summary>
public sealed class FakePersonGenerator
{
    /// <summary>Reserved for documentation (RFC 2606), so mail can never reach a real person.</summary>
    public const string EmailDomain = "example.com";

    private const string TestPersonalNumbersResource = "DBAnonymizer.Data.TestPersonalNumbers.txt";
    private static readonly Lazy<string[]> TestPersonalNumbersList = new(LoadTestPersonalNumbers);

    private readonly Faker _faker;
    private readonly string _locale;
    private long _sequence;
    private string[]? _personalNumberPool;
    private int _personalNumberIndex;

    public FakePersonGenerator(int? seed = null, string locale = "en")
    {
        _locale = locale;
        _faker = new Faker(locale);
        if (seed.HasValue)
        {
            _faker.Random = new Randomizer(seed.Value);
        }
    }

    /// <summary>How many personal numbers can still be handed out before they start to repeat.</summary>
    public int RemainingPersonalNumbers => _personalNumberPool == null
        ? TestPersonalNumbersList.Value.Length
        : _personalNumberPool.Length - _personalNumberIndex;

    /// <param name="includePersonalNumber">
    /// Only take a personal number when it is used, so tables that don't need one
    /// don't use up the limited list of test numbers.
    /// </param>
    public FakePerson Next(bool includePersonalNumber = true)
    {
        var gender = _faker.PickRandom<Bogus.DataSets.Name.Gender>();
        var firstName = _faker.Name.FirstName(gender);
        var lastName = _faker.Name.LastName(gender);
        // Transliterate first, so names in e.g. Cyrillic still give readable addresses.
        var asciiFirst = OrFallback(ToAscii(Transliterater.Translate(firstName, _locale)), "user");
        var asciiLast = OrFallback(ToAscii(Transliterater.Translate(lastName, _locale)), "anon");

        // Unique by construction: the base never ends in a digit, and the sequence number
        // after it is unique within this generator. Nothing has to be remembered, so memory
        // stays flat no matter how many rows are generated.
        var sequence = ++_sequence;
        var email = $"{WithoutTrailingDigits($"{asciiFirst}.{asciiLast}", "user")}{sequence}@{EmailDomain}";
        var usernameBase = ToAscii(Transliterater.Translate(_faker.Internet.UserName(firstName, lastName), _locale), "._");
        var username = $"{WithoutTrailingDigits(usernameBase, asciiFirst)}{sequence}";

        return new FakePerson(
            firstName,
            lastName,
            email,
            username,
            GeneratePhone(),
            includePersonalNumber ? NextPersonalNumber() : "");
    }

    public IEnumerable<FakePerson> Generate(long count, bool includePersonalNumber = true)
    {
        for (long i = 0; i < count; i++)
        {
            yield return Next(includePersonalNumber);
        }
    }

    /// <summary>
    /// Skatteverket's official test personal numbers (yyyymmdd-nnnn). They are valid,
    /// so applications that check them accept them, but they never belong to a real
    /// person. A generated random number with a valid check digit very often would.
    /// </summary>
    public static IReadOnlyList<string> TestPersonalNumbers => TestPersonalNumbersList.Value;

    /// <summary>
    /// The next test number, in random order. When every number has been used, the
    /// list is shuffled again, so tables with more rows than numbers get repeats.
    /// </summary>
    private string NextPersonalNumber()
    {
        if (_personalNumberPool == null || _personalNumberIndex >= _personalNumberPool.Length)
        {
            _personalNumberPool = _faker.Random.Shuffle(TestPersonalNumbersList.Value).ToArray();
            _personalNumberIndex = 0;
        }
        return _personalNumberPool[_personalNumberIndex++];
    }

    private static string[] LoadTestPersonalNumbers()
    {
        using var stream = typeof(FakePersonGenerator).Assembly.GetManifestResourceStream(TestPersonalNumbersResource)
            ?? throw new InvalidOperationException($"Embedded resource {TestPersonalNumbersResource} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        var numbers = new List<string>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0 && !line.StartsWith('#'))
            {
                numbers.Add(line.Trim());
            }
        }
        return numbers.ToArray();
    }

    /// <summary>
    /// A North American number in the 555-0100 to 555-0199 range, which is reserved for
    /// fictional use in every area code, so it can never reach a real person.
    /// </summary>
    private string GeneratePhone() =>
        $"({_faker.Random.Int(2, 9)}{_faker.Random.Int(0, 9)}{_faker.Random.Int(0, 9)}) 555-01{_faker.Random.Int(0, 99):D2}";

    /// <summary>Luhn check digit as used by Swedish personal numbers (weights 2,1,2,1,...) over the 9 digits yymmddnnn.</summary>
    public static int LuhnCheckDigit(string digits)
    {
        var sum = 0;
        for (var i = 0; i < digits.Length; i++)
        {
            var product = (digits[i] - '0') * (i % 2 == 0 ? 2 : 1);
            sum += product > 9 ? product - 9 : product;
        }
        return (10 - sum % 10) % 10;
    }

    /// <summary>
    /// Lower-case ASCII version of a value: accents are removed, letters such as
    /// 'ø' and 'ß' are transliterated, and everything else that is not a letter,
    /// a digit or one of <paramref name="allowedSymbols"/> is dropped.
    /// </summary>
    public static string ToAscii(string value, string allowedSymbols = "")
    {
        var builder = new StringBuilder(value.Length);
        foreach (var c in value.Normalize(NormalizationForm.FormD).ToLowerInvariant())
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }
            switch (c)
            {
                case >= 'a' and <= 'z':
                case >= '0' and <= '9':
                    builder.Append(c);
                    break;
                case 'ø': builder.Append('o'); break;
                case 'æ': builder.Append("ae"); break;
                case 'œ': builder.Append("oe"); break;
                case 'ß': builder.Append("ss"); break;
                case 'đ': builder.Append('d'); break;
                case 'ł': builder.Append('l'); break;
                case 'þ': builder.Append("th"); break;
                default:
                    if (allowedSymbols.Contains(c))
                    {
                        builder.Append(c);
                    }
                    break;
            }
        }
        return builder.ToString().Trim('.', '_');
    }

    private static string OrFallback(string value, string fallback) =>
        string.IsNullOrEmpty(value) ? fallback : value;

    private static readonly char[] TrailingDigitsAndSeparators = "0123456789._".ToCharArray();

    /// <summary>
    /// Removes trailing digits and separators, so the value ends in a letter and a number
    /// can be appended unambiguously.
    /// </summary>
    private static string WithoutTrailingDigits(string value, string fallback) =>
        OrFallback(value.TrimEnd(TrailingDigitsAndSeparators), fallback);
}
