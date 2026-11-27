using Microsoft.Extensions.Configuration;

namespace DBAnonymizer.Tests;

public class ProtectionCheckTests
{
    private static AnonymizerOptions Options(bool restrict, int runs, long rows) =>
        new() { RestrictConnections = restrict, MaxConcurrentRuns = runs, MaxRowsPerRun = rows };

    private static string[] Settings(AnonymizerOptions options, bool isDevelopment) =>
        ProtectionCheck.GetDisabledProtections(options, isDevelopment).Select(p => p.Setting).ToArray();

    private static AnonymizerOptions Bind(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "src", "DBAnonymizer.sln")))
        {
            dir = dir.Parent;
        }
        Assert.True(dir is not null, "Could not find src/DBAnonymizer.sln above the test output folder.");
        var config = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(dir!.FullName, "src", fileName))
            .Build();
        return config.GetSection(AnonymizerOptions.SectionName).Get<AnonymizerOptions>()!;
    }

    [Fact]
    public void Lists_restrict_connections_when_it_is_off_in_production() =>
        Assert.Equal(["RestrictConnections"], Settings(Options(false, 2, 1000000), false));

    [Fact]
    public void Hosted_defaults_have_no_disabled_protections() =>
        Assert.Empty(Settings(Bind("appsettings.json"), false));

    [Fact]
    public void Development_settings_show_no_warning() =>
        Assert.Empty(Settings(Bind("appsettings.Development.json"), true));

    [Fact]
    public void Lists_only_the_row_limit_when_only_it_is_off() =>
        Assert.Equal(["MaxRowsPerRun"], Settings(Options(true, 2, 0), false));

    [Theory]
    [InlineData(-1, 1000000, "MaxConcurrentRuns")]
    [InlineData(2, -1, "MaxRowsPerRun")]
    public void Negative_limits_count_as_off(int runs, long rows, string expected) =>
        Assert.Equal([expected], Settings(Options(true, runs, rows), false));

    [Theory]
    [InlineData(1, 1000000)]
    [InlineData(2, 1)]
    public void Smallest_valid_limit_of_one_is_not_off(int runs, long rows) =>
        Assert.Empty(Settings(Options(true, runs, rows), false));

    [Fact]
    public void Lists_every_protection_in_order_when_all_are_off() =>
        Assert.Equal(["RestrictConnections", "MaxConcurrentRuns", "MaxRowsPerRun"], Settings(Options(false, 0, 0), false));
}
