using BlazorPro.BlazorSize;
using Bunit;
using DBAnonymizer.Components;
using DBAnonymizer.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

namespace DBAnonymizer.Tests;

public sealed class ProtectionsWarningTests : IAsyncDisposable
{
    private readonly BunitContext _context = new();

    public ProtectionsWarningTests() => _context.JSInterop.Mode = JSRuntimeMode.Loose;

    public ValueTask DisposeAsync() => _context.DisposeAsync();

    private void Configure(string environment, bool restrict, int runs, long rows)
    {
        _context.Services.AddSingleton(Microsoft.Extensions.Options.Options.Create(
            new AnonymizerOptions { RestrictConnections = restrict, MaxConcurrentRuns = runs, MaxRowsPerRun = rows }));
        _context.Services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = environment });
    }

    [Fact]
    public void Names_the_protection_that_is_off_in_production()
    {
        Configure("Production", false, 2, 1000000);
        var warning = _context.Render<ProtectionsWarning>().Find(".protections-warning");
        Assert.Contains("RestrictConnections", warning.TextContent);
        Assert.DoesNotContain("MaxRowsPerRun", warning.TextContent);
    }

    [Theory]
    [InlineData("Staging")]
    [InlineData("Production")]
    public void Shows_the_banner_outside_development(string environment)
    {
        Configure(environment, false, 2, 1000000);
        Assert.Single(_context.Render<ProtectionsWarning>().FindAll(".protections-warning"));
    }

    [Fact]
    public void Shows_nothing_with_the_hosted_defaults()
    {
        Configure("Production", true, 2, 1000000);
        Assert.Empty(_context.Render<ProtectionsWarning>().FindAll(".protections-warning"));
    }

    [Fact]
    public void Shows_nothing_in_development()
    {
        Configure("Development", false, 0, 0);
        Assert.Empty(_context.Render<ProtectionsWarning>().FindAll(".protections-warning"));
    }

    [Fact]
    public void Layout_still_renders_the_page_when_every_protection_is_off()
    {
        Configure("Production", false, 0, 0);
        _context.Services.AddScoped<MessageService>();
        _context.Services.AddMediaQueryService();
        var layout = _context.Render<MainLayout>(p => p.Add(l => l.Body, "<p id=\"page-body\">Page</p>"));
        Assert.Contains("RestrictConnections", layout.Find(".protections-warning").TextContent);
        Assert.Equal("Page", layout.Find("#page-body").TextContent);
        Assert.True(layout.Markup.IndexOf("protections-warning", StringComparison.Ordinal)
            < layout.Markup.IndexOf("page-body", StringComparison.Ordinal));
    }
}
