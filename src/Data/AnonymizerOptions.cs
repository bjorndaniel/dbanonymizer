namespace DBAnonymizer;

/// <summary>Settings from the "Anonymizer" configuration section.</summary>
public sealed class AnonymizerOptions
{
    public const string SectionName = "Anonymizer";

    /// <summary>
    /// For a publicly hosted instance: only SQL logins, no Windows/managed-identity
    /// authentication, no local or private addresses, and generic connection errors.
    /// </summary>
    public bool RestrictConnections { get; set; }

    /// <summary>How many runs may execute at the same time on this server. 0 means no limit.</summary>
    public int MaxConcurrentRuns { get; set; }

    /// <summary>The maximum total number of rows in one run. 0 means no limit.</summary>
    public long MaxRowsPerRun { get; set; }
}

/// <summary>Limits how many anonymization runs execute at once on this server.</summary>
public sealed class RunLimiter : IDisposable
{
    private readonly SemaphoreSlim? _semaphore;

    public RunLimiter(IOptions<AnonymizerOptions> options)
    {
        var max = options.Value.MaxConcurrentRuns;
        _semaphore = max > 0 ? new SemaphoreSlim(max, max) : null;
    }

    /// <summary>Takes a slot without waiting. Returns false when every slot is in use.</summary>
    public bool TryEnter() => _semaphore?.Wait(0) ?? true;

    public void Exit() => _semaphore?.Release();

    public void Dispose() => _semaphore?.Dispose();
}
