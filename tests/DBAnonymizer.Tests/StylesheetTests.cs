using System.Globalization;
using System.Text.RegularExpressions;

namespace DBAnonymizer.Tests;

/// <summary>Reads the stylesheets and checks the colours against WCAG 2 (UX33) and the reduced-motion rule (UX35).</summary>
public sealed partial class StylesheetTests
{
    private const string Page = "#555555";
    private const string Hover = "#626262";

    private static string SourceFile(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "wwwroot", "css", relative);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }
            dir = dir.Parent;
        }
        throw new FileNotFoundException($"{relative} not found above {AppContext.BaseDirectory}");
    }

    /// <summary>The merged declarations of every rule that lists exactly this selector.</summary>
    private static Dictionary<string, string> Rule(string css, string selector)
    {
        css = CommentRegex().Replace(css, "");
        var declarations = new Dictionary<string, string>();
        foreach (Match block in BlockRegex().Matches(css))
        {
            var selectors = block.Groups[1].Value.Split(',').Select(s => s.Trim());
            if (!selectors.Contains(selector))
            {
                continue;
            }
            foreach (var declaration in block.Groups[2].Value.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = declaration.Split(':', 2);
                if (parts.Length == 2)
                {
                    declarations[parts[0].Trim()] = parts[1].Replace("!important", "").Trim();
                }
            }
        }
        Assert.True(declarations.Count > 0, $"no rule for {selector}");
        return declarations;
    }

    private static string Colour(string selector, string property) =>
        Rule(SourceFile("site.css"), selector)[property];

    private static double Luminance(string hex)
    {
        Assert.Matches("^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6})$", hex);
        if (hex.Length == 4)
        {
            hex = "#" + string.Concat(hex.Skip(1).Select(c => $"{c}{c}"));
        }
        double Channel(int offset)
        {
            var c = int.Parse(hex.AsSpan(offset, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(1) + 0.7152 * Channel(3) + 0.0722 * Channel(5);
    }

    private static double Ratio(string a, string b)
    {
        var (hi, lo) = (Math.Max(Luminance(a), Luminance(b)), Math.Min(Luminance(a), Luminance(b)));
        return (hi + 0.05) / (lo + 0.05);
    }

    public static TheoryData<string, string> Pairs()
    {
        var data = new TheoryData<string, string>();
        foreach (var selector in new[]
        {
            ".mastfoot", ".text-muted-app", ".column-type", ".column-not-text", ".text-danger-app",
            "#jsonContainer .json-formatter-key", "#jsonContainer .json-formatter-number",
            "#jsonContainer .json-formatter-boolean", "#jsonContainer .json-formatter-bracket",
            "#jsonContainer .json-formatter-url", "#jsonContainer .json-formatter-preview-text"
        })
        {
            data.Add(selector, "page");
        }
        data.Add(".column-type", "hover");
        data.Add(".column-not-text", "hover");
        data.Add(".column-type", "selected");
        data.Add(".column-not-text", "selected");
        data.Add("white", "selected");
        data.Add("white", ".btn-primary");
        data.Add("white", ".btn-success");
        foreach (var state in new[] { ":not(:disabled):not(.disabled):hover", ":not(:disabled):not(.disabled):focus", ":not(:disabled):not(.disabled):active", ":disabled" })
        {
            data.Add("white", ".btn-primary" + state);
            data.Add("white", ".btn-success" + state);
        }
        data.Add("#blazor-error-ui", "own");
        return data;
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void Text_colours_meet_4_5_to_1(string foreground, string background)
    {
        var fg = foreground == "white" ? "#ffffff" : Colour(foreground, "color");
        var bg = background switch
        {
            "page" => Page,
            "hover" => Hover,
            "selected" => Colour(".row-selected", "background-color"),
            "own" => Colour("#blazor-error-ui", "background"),
            _ => Colour(background, "background-color")
        };

        Assert.True(Ratio(fg, bg) >= 4.5, $"{foreground} {fg} on {background} {bg} is {Ratio(fg, bg):0.00}:1");
    }

    [Fact]
    public void Faded_text_is_not_dimmed_with_opacity()
    {
        var css = SourceFile("site.css");
        Assert.DoesNotContain("opacity", Rule(css, ".column-not-text").Keys);
        Assert.DoesNotContain("opacity", Rule(css, "#jsonContainer .json-formatter-preview-text").Keys);
        Assert.Equal("1", Rule(css, "#jsonContainer .json-formatter-children.json-formatter-empty")["opacity"]);
        Assert.Equal("1", Rule(css, "#jsonContainer .json-formatter-row:hover > a > .json-formatter-preview-text")["opacity"]);
    }

    [Fact]
    public void Loader_stops_under_reduced_motion()
    {
        var css = CommentRegex().Replace(SourceFile("loader.css"), "");
        var media = Regex.Match(css, @"@media\s*\(prefers-reduced-motion:\s*reduce\)\s*\{(?<body>.*)\}", RegexOptions.Singleline);

        Assert.True(media.Success, "no prefers-reduced-motion: reduce block");
        Assert.Equal("none", Rule(media.Groups["body"].Value, ".cssload-cssload-loader-line-wrap-wrap")["animation"]);
    }

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex CommentRegex();

    [GeneratedRegex(@"([^{}]+)\{([^{}]*)\}")]
    private static partial Regex BlockRegex();
}
