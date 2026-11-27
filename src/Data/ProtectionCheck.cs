namespace DBAnonymizer;

/// <summary>A hosted protection that is switched off, and what that allows.</summary>
public sealed record DisabledProtection(string Setting, string Effect);

public static class ProtectionCheck
{
    /// <summary>
    /// Lists the hosted protections that are off. Nothing is listed in Development, where
    /// they are off by design. A limit of 0 or less means no limit, as in the code that applies it.
    /// </summary>
    public static IReadOnlyList<DisabledProtection> GetDisabledProtections(AnonymizerOptions options, bool isDevelopment)
    {
        List<DisabledProtection> disabled = [];
        if (isDevelopment)
        {
            return disabled;
        }
        if (!options.RestrictConnections)
        {
            disabled.Add(new("RestrictConnections", "allows connections to any address, including private networks, with any sign-in method"));
        }
        if (options.MaxConcurrentRuns <= 0)
        {
            disabled.Add(new("MaxConcurrentRuns", "no limit on runs at the same time"));
        }
        if (options.MaxRowsPerRun <= 0)
        {
            disabled.Add(new("MaxRowsPerRun", "no limit on rows per run"));
        }
        return disabled;
    }
}
