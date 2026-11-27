using Microsoft.AspNetCore.Components;
using Bunit;

namespace DBAnonymizer.Tests;

/// <summary>The values-to-keep dialog: every control is a labelled button or input.</summary>
public sealed class ItemsToKeepModalTests : IDisposable
{
    private readonly BunitContext _context = new();

    public ItemsToKeepModalTests() => _context.JSInterop.Mode = JSRuntimeMode.Loose;

    public void Dispose() => _context.Dispose();

    private IRenderedComponent<DBAnonymizer.Components.ItemsToKeepModal> Render(params string[] values) =>
        _context.Render<DBAnonymizer.Components.ItemsToKeepModal>(parameters => parameters
            .Add(p => p.ReplaceObject, new ReplaceObject { ValuesToKeep = values.Select(v => new ItemToKeep { Value = v }).ToList() }));

    [Fact]
    public async Task Add_and_remove_are_buttons()
    {
        var page = Render("a", "b");

        var add = page.FindAll("button").Single(b => b.TextContent.Trim() == "Add value");
        Assert.Equal("button", add.GetAttribute("type"));
        await add.ClickAsync(new());
        Assert.Equal(3, page.FindAll("input").Count);

        await page.FindAll("button").First(b => b.TextContent.Trim() == "Remove").ClickAsync(new());
        var values = page.FindAll("input").Select(i => i.GetAttribute("value") ?? "").ToList();
        Assert.Equal(new[] { "b", "" }, values);

        var clickable = page.FindAll("*").Where(e => e.Attributes.Any(a => a.Name == "blazor:onclick"));
        Assert.All(clickable, e => Assert.Equal("button", e.LocalName));
    }

    private const string Focus = "Blazor._internal.domWrapper.focus";

    private string? LastFocusedId() =>
        ((ElementReference)_context.JSInterop.Invocations.Last(i => i.Identifier == Focus).Arguments[0]!).Id;

    private static string? RefId(IRenderedComponent<DBAnonymizer.Components.ItemsToKeepModal> page, string label) =>
        page.FindAll("button").Single(b => b.GetAttribute("aria-label") == label || b.TextContent.Trim() == label)
            .Attributes.Single(a => a.Name.EndsWith("elementreference", StringComparison.OrdinalIgnoreCase)).Value;

    [Fact]
    public async Task Removing_the_last_row_focuses_the_previous_remove_button()
    {
        var page = Render("a", "b", "c");

        var expected = RefId(page, "Remove value 2");

        await page.Find("button[aria-label='Remove value 3']").ClickAsync(new());

        Assert.False(string.IsNullOrEmpty(expected));
        Assert.Equal(expected, LastFocusedId());
    }

    [Fact]
    public async Task Removing_the_first_row_focuses_the_new_first_remove_button()
    {
        var page = Render("a", "b", "c");

        var expected = RefId(page, "Remove value 1");

        await page.Find("button[aria-label='Remove value 1']").ClickAsync(new());

        Assert.False(string.IsNullOrEmpty(expected));
        Assert.Equal(expected, LastFocusedId());
    }

    [Fact]
    public async Task Removing_a_middle_row_focuses_the_previous_remove_button()
    {
        var page = Render("a", "b", "c");
        var expected = RefId(page, "Remove value 1");

        await page.Find("button[aria-label='Remove value 2']").ClickAsync(new());

        Assert.False(string.IsNullOrEmpty(expected));
        Assert.Equal(expected, LastFocusedId());
    }

    [Fact]
    public async Task Removing_the_last_remaining_row_focuses_Add_value()
    {
        var page = Render("a");

        var expected = RefId(page, "Add value");

        await page.Find("button[aria-label='Remove value 1']").ClickAsync(new());

        Assert.Empty(page.FindAll("input"));
        Assert.False(string.IsNullOrEmpty(expected));
        Assert.Equal(expected, LastFocusedId());
    }

    [Fact]
    public void Value_inputs_have_unique_labels()
    {
        var page = Render("a", "b");

        var labels = page.FindAll("input").Select(i => i.GetAttribute("aria-label")).ToList();

        Assert.Equal(new[] { "Value to keep 1", "Value to keep 2" }, labels);
        var removes = page.FindAll("button").Where(b => b.TextContent.Trim() == "Remove").Select(b => b.GetAttribute("aria-label"));
        Assert.Equal(new[] { "Remove value 1", "Remove value 2" }, removes);
    }
}
