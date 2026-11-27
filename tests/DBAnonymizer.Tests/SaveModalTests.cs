using Blazored.LocalStorage;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace DBAnonymizer.Tests;

/// <summary>The Save dialog's name field and its error message.</summary>
public sealed class SaveModalTests : IDisposable
{
    private readonly BunitContext _context = new();

    public SaveModalTests()
    {
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Services.AddBlazoredLocalStorage();
        _context.Services.AddScoped<ConfigStore>();
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task Name_label_points_to_the_input_and_the_error_uses_the_readable_colour()
    {
        var page = _context.Render<DBAnonymizer.Components.SaveModal>(parameters => parameters
            .Add(p => p.SaveConfigData, new DBAnonymizerConfig()));

        Assert.NotEmpty(page.FindAll("label[for=configName]"));
        Assert.NotEmpty(page.FindAll("input#configName"));

        await page.FindAll("button").Single(b => b.TextContent.Trim() == "Save").ClickAsync(new());

        var error = page.Find("small.text-danger-app");
        Assert.Equal("Enter a name for the config.", error.TextContent.Trim());
    }
}
