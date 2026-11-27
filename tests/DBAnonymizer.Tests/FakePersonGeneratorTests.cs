using System.Text.RegularExpressions;

namespace DBAnonymizer.Tests;

public class FakePersonGeneratorTests
{
    [Fact]
    public void LuhnCheckDigit_matches_known_valid_personal_number()
    {
        // 811218-9876 is the example number Skatteverket uses.
        Assert.Equal(6, FakePersonGenerator.LuhnCheckDigit("811218987"));
    }

    [Fact]
    public void Embedded_test_personal_numbers_are_valid_unique_and_plausible()
    {
        var numbers = FakePersonGenerator.TestPersonalNumbers;

        Assert.True(numbers.Count > 30_000, $"Only {numbers.Count} test numbers loaded.");
        Assert.Equal(numbers.Count, numbers.Distinct().Count());
        foreach (var number in numbers)
        {
            Assert.Matches(@"^(19|20)\d{6}-\d{4}$", number);
            var digits = number[2..8] + number[9..12];
            Assert.Equal(FakePersonGenerator.LuhnCheckDigit(digits), number[12] - '0');
            Assert.True(DateTime.TryParseExact(number[..8], "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var birthDate), number);
            Assert.InRange(birthDate.Year, 1930, 2019);
        }
    }

    [Fact]
    public void Personal_numbers_come_from_the_test_list_and_are_unique_until_it_runs_out()
    {
        var testNumbers = FakePersonGenerator.TestPersonalNumbers.ToHashSet();
        var generator = new FakePersonGenerator(seed: 1);

        var firstRound = generator.Generate(testNumbers.Count).Select(p => p.PersonalNumber).ToList();
        Assert.Equal(testNumbers.Count, firstRound.Distinct().Count());
        Assert.All(firstRound, n => Assert.Contains(n, testNumbers));

        // After the list is used up, numbers repeat instead of being made up.
        Assert.Contains(generator.Next().PersonalNumber, testNumbers);
    }

    [Fact]
    public void Emails_and_usernames_are_ascii_and_unique_even_when_names_repeat()
    {
        // 20 000 people is far more than there are distinct first/last name pairs in small locales.
        var generator = new FakePersonGenerator(seed: 2);
        var people = generator.Generate(20_000).ToList();

        Assert.Equal(people.Count, people.Select(p => p.Email).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(people.Count, people.Select(p => p.Username).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(people, p => Assert.Matches(@"^[a-z0-9]+(\.[a-z0-9]+)*@example\.com$", p.Email));
        Assert.All(people, p => Assert.Matches(@"^[a-z0-9._]+$", p.Username));
    }

    [Theory]
    [InlineData("ru")]
    [InlineData("sv")]
    [InlineData("el")]
    public void Emails_are_ascii_for_non_english_locales(string locale)
    {
        var generator = new FakePersonGenerator(seed: 3, locale: locale);
        Assert.All(generator.Generate(500), p => Assert.Matches(@"^[a-z0-9.]+@example\.com$", p.Email));
    }

    [Fact]
    public void Email_is_built_from_the_same_persons_name()
    {
        var generator = new FakePersonGenerator(seed: 4);
        Assert.All(generator.Generate(200), p =>
            Assert.StartsWith($"{FakePersonGenerator.ToAscii(p.FirstName)}.{FakePersonGenerator.ToAscii(p.LastName)}", p.Email));
    }

    [Fact]
    public void Same_seed_gives_same_people()
    {
        var first = new FakePersonGenerator(seed: 42).Generate(50).ToList();
        var second = new FakePersonGenerator(seed: 42).Generate(50).ToList();
        Assert.Equal(first, second);
    }

    [Fact]
    public void Phone_numbers_are_in_the_range_reserved_for_fiction()
    {
        var generator = new FakePersonGenerator(seed: 5);
        Assert.All(generator.Generate(1_000), p => Assert.Matches(@"^\([2-9]\d{2}\) 555-01\d{2}$", p.Phone));
    }

    [Fact]
    public void Personal_numbers_are_only_used_up_when_asked_for()
    {
        var generator = new FakePersonGenerator(seed: 8);
        var total = FakePersonGenerator.TestPersonalNumbers.Count;

        var withoutNumbers = generator.Generate(100, includePersonalNumber: false).ToList();
        Assert.All(withoutNumbers, p => Assert.Equal("", p.PersonalNumber));
        Assert.Equal(total, generator.RemainingPersonalNumbers);

        generator.Generate(10).ToList();
        Assert.Equal(total - 10, generator.RemainingPersonalNumbers);
    }

    [Fact]
    public void Emails_and_usernames_stay_unique_when_a_base_ends_in_digits()
    {
        // The sequence number is appended after the base, so "x1" + "1" and "x" + "11"
        // must never both appear. Bases never end in a digit, which rules that out.
        var generator = new FakePersonGenerator(seed: 10);
        var people = generator.Generate(5_000).ToList();
        Assert.All(people, p => Assert.Matches(@"^.*[a-z]\d+$", p.Username));
        Assert.All(people, p => Assert.Matches(@"^.*[a-z]\d+@example\.com$", p.Email));
    }

    [Theory]
    [InlineData("Åsa Öberg-Ström", "", "asaobergstrom")]
    [InlineData("Søren Ærø", "", "sorenaero")]
    [InlineData("O'Brien", "", "obrien")]
    [InlineData("Straße", "", "strasse")]
    [InlineData("John.Doe_12", "._", "john.doe_12")]
    [InlineData(".leading.", ".", "leading")]
    [InlineData("Иван", "", "")]
    public void ToAscii_folds_to_lower_case_ascii(string input, string allowed, string expected)
    {
        Assert.Equal(expected, FakePersonGenerator.ToAscii(input, allowed));
    }

    [Fact]
    public void Every_replace_type_produces_a_value()
    {
        var person = new FakePersonGenerator(seed: 6).Next();
        Assert.All(ReplaceTypes.All, type => Assert.False(string.IsNullOrEmpty(ReplaceTypes.GetValue(type, person))));
        Assert.Null(ReplaceTypes.GetValue("Not a type", person));
    }

    [Fact]
    public void Combined_replace_types_use_both_names()
    {
        var person = new FakePerson("Emma", "Johnson", "emma.johnson@example.com", "emmaj", "555-1234", "19300101-6595");
        Assert.Equal("Emma Johnson", ReplaceTypes.GetValue(ReplaceTypes.FirstAndLastName, person));
        Assert.Equal("Emma.Johnson", ReplaceTypes.GetValue(ReplaceTypes.FirstDotLast, person));
    }
}
