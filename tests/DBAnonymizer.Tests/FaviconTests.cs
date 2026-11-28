using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace DBAnonymizer.Tests;

/// <summary>Checks the site icons: the vendored files match bjorndaniel.se by hash and the page head links them (CHORE-008).</summary>
public sealed partial class FaviconTests
{
    private const string OldDefaultFavicon = "26dc5ff4bfb9213291735808465e156d4a4691135f3815e3613761243e1f69c3";
    private const string SiteFavicon = "4db866d850305efd08555eb7f2968142306c4f0b86fe661657e942a037bf5b3c";
    private const string Favicon16 = "946918751ddae992fff174981500fd6d766ff0b7a1330b02ca7160edcd4809a0";
    private const string Favicon32 = "d370afa3d71ce62d7327bbda3185e0b026c35c748d360ba74040455a6f842c21";
    private const string AppleTouch = "18b48dcea33ec65c729541ed56beae8c347641b3d9fa2d1cea1bcac822bc42f3";
    private const string SafariPinned = "ba4dc1ee2194afb7f2d252174502c2202a1fac56704382ddeb9c4f6ee86c5257";

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "src", "wwwroot")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException($"src/wwwroot not found above {AppContext.BaseDirectory}");
    }

    private static string Wwwroot(string relative) => Path.Combine(RepoRoot(), "src", "wwwroot", relative);

    private static string Sha256(string path) =>
        Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    private static string Head() => File.ReadAllText(Path.Combine(RepoRoot(), "src", "Pages", "_Host.cshtml"));

    /// <summary>Every link tag in the page head, as its attributes.</summary>
    private static List<Dictionary<string, string>> Links()
    {
        var links = new List<Dictionary<string, string>>();
        foreach (Match tag in LinkTagRegex().Matches(Head()))
        {
            links.Add(AttributeRegex().Matches(tag.Value).ToDictionary(a => a.Groups[1].Value, a => a.Groups[2].Value));
        }
        return links;
    }

    [Fact]
    public void Root_favicon_is_the_site_favicon()
    {
        Assert.Equal(SiteFavicon, Sha256(Wwwroot("favicon.ico")));
    }

    [Fact]
    public void Old_default_favicon_is_gone()
    {
        var icons = Directory.GetFiles(Path.Combine(RepoRoot(), "src"), "favicon.ico", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .ToList();

        var icon = Assert.Single(icons);
        Assert.NotEqual(OldDefaultFavicon, Sha256(icon));
    }

    [Theory]
    [InlineData("img/icons/favicon-32x32.png", Favicon32)]
    [InlineData("img/icons/favicon-16x16.png", Favicon16)]
    [InlineData("img/icons/apple-touch-icon.png", AppleTouch)]
    [InlineData("img/icons/safari-pinned-tab.svg", SafariPinned)]
    public void Icon_file_is_the_site_icon(string relative, string expected)
    {
        Assert.Equal(expected, Sha256(Wwwroot(relative)));
    }

    [Fact]
    public void Head_links_the_site_icon_set()
    {
        var links = Links();

        var png32 = Assert.Single(links, l => l.GetValueOrDefault("rel") == "icon" && l.GetValueOrDefault("sizes") == "32x32");
        Assert.Equal("image/png", png32["type"]);
        Assert.Equal("img/icons/favicon-32x32.png", png32["href"]);

        var png16 = Assert.Single(links, l => l.GetValueOrDefault("rel") == "icon" && l.GetValueOrDefault("sizes") == "16x16");
        Assert.Equal("image/png", png16["type"]);
        Assert.Equal("img/icons/favicon-16x16.png", png16["href"]);

        var apple = Assert.Single(links, l => l.GetValueOrDefault("rel") == "apple-touch-icon");
        Assert.Equal("img/icons/apple-touch-icon.png", apple["href"]);

        var mask = Assert.Single(links, l => l.GetValueOrDefault("rel") == "mask-icon");
        Assert.Equal("img/icons/safari-pinned-tab.svg", mask["href"]);
        Assert.Equal("#191919", mask["color"]);
    }

    [Fact]
    public void Head_links_the_root_favicon()
    {
        var icon = Assert.Single(Links(), l => l.GetValueOrDefault("rel") == "icon" && !l.ContainsKey("sizes"));
        Assert.Equal("favicon.ico", icon["href"]);
        Assert.True(File.Exists(Wwwroot(icon["href"])));
    }

    [Fact]
    public void Every_icon_href_resolves_to_a_local_file()
    {
        var hrefs = Links().Where(l => l.ContainsKey("rel") && l["rel"].Contains("icon")).Select(l => l["href"]).ToList();

        Assert.Equal(5, hrefs.Count);
        foreach (var href in hrefs)
        {
            Assert.False(href.StartsWith("http", StringComparison.OrdinalIgnoreCase) || href.StartsWith("//", StringComparison.Ordinal), href);
            Assert.True(File.Exists(Wwwroot(href)), $"{href} not found under src/wwwroot");
        }
    }

    [Fact]
    public void No_web_manifest_is_declared_or_served()
    {
        Assert.DoesNotContain(Links(), l => l.GetValueOrDefault("rel") == "manifest");
        Assert.False(File.Exists(Wwwroot("site.webmanifest")));
    }

    [Fact]
    public void Every_script_is_external()
    {
        foreach (Match tag in ScriptTagRegex().Matches(Head()))
        {
            Assert.Contains("src=", tag.Value);
        }
    }

    [GeneratedRegex(@"<link\b[^>]*>")]
    private static partial Regex LinkTagRegex();

    [GeneratedRegex(@"(\w[\w-]*)\s*=\s*""([^""]*)""")]
    private static partial Regex AttributeRegex();

    [GeneratedRegex(@"<script\b[^>]*>")]
    private static partial Regex ScriptTagRegex();
}
