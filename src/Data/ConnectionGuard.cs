namespace DBAnonymizer;

public sealed class ConnectionRejectedException : Exception
{
    public ConnectionRejectedException(string message) : base(message) { }
}

/// <summary>
/// Checks connection strings before the server connects anywhere. When connections are
/// restricted (the publicly hosted version), the server must not be usable to reach
/// internal networks, or to hand out its own identity, on behalf of a visitor.
/// </summary>
public static class ConnectionGuard
{
    private static readonly SqlAuthenticationMethod[] AllowedAuthentication =
    {
        SqlAuthenticationMethod.NotSpecified,
        SqlAuthenticationMethod.SqlPassword,
        SqlAuthenticationMethod.ActiveDirectoryServicePrincipal
    };

    /// <summary>Azure's platform endpoint (wireserver). Public range, but internal to every Azure host.</summary>
    private static readonly IPAddress AzureWireServer = IPAddress.Parse("168.63.129.16");

    private const string RunLocally = "This is not allowed on the hosted version. Run the application locally instead.";

    /// <summary>
    /// Returns the connection string to use, or throws <see cref="ConnectionRejectedException"/>.
    /// </summary>
    public static async Task<string> PrepareAsync(string connectionString, AnonymizerOptions options, CancellationToken cancellationToken = default)
    {
        SqlConnectionStringBuilder builder;
        try
        {
            builder = new SqlConnectionStringBuilder(connectionString);
        }
        catch (Exception e) when (e is ArgumentException or FormatException or KeyNotFoundException)
        {
            throw new ConnectionRejectedException("The connection string is not valid.");
        }
        if (string.IsNullOrWhiteSpace(builder.DataSource))
        {
            throw new ConnectionRejectedException("The connection string has no server (Data Source).");
        }
        if (!options.RestrictConnections)
        {
            return builder.ConnectionString;
        }

        if (builder.IntegratedSecurity)
        {
            throw new ConnectionRejectedException($"Windows authentication (Integrated Security) is not allowed. Use a SQL login. {RunLocally}");
        }
        if (!AllowedAuthentication.Contains(builder.Authentication))
        {
            throw new ConnectionRejectedException($"Authentication={builder.Authentication} is not allowed. Use a SQL login. {RunLocally}");
        }
        if (string.IsNullOrWhiteSpace(builder.UserID))
        {
            throw new ConnectionRejectedException("The connection string needs a user name (User ID) and password.");
        }
        if (!string.IsNullOrEmpty(builder.AttachDBFilename) || builder.UserInstance)
        {
            throw new ConnectionRejectedException($"AttachDBFilename and User Instance are not allowed. {RunLocally}");
        }
        if (!string.IsNullOrEmpty(builder.FailoverPartner))
        {
            throw new ConnectionRejectedException($"Failover Partner is not allowed. {RunLocally}");
        }

        var host = GetHost(builder.DataSource);
        IPAddress[] addresses;
        if (IPAddress.TryParse(host, out var literal))
        {
            addresses = new[] { literal };
        }
        else
        {
            try
            {
                addresses = await Dns.GetHostAddressesAsync(host, cancellationToken).ConfigureAwait(false);
            }
            catch (SocketException)
            {
                throw new ConnectionRejectedException($"Could not find the server '{host}'.");
            }
        }
        if (addresses.Length == 0 || addresses.Any(IsInternal))
        {
            throw new ConnectionRejectedException($"Connections to local, private or internal addresses are not allowed. {RunLocally}");
        }

        builder.ConnectTimeout = Math.Clamp(builder.ConnectTimeout, 1, 30);
        return builder.ConnectionString;
    }

    /// <summary>The host name in a Data Source such as "tcp:server.example.com,1433" or "server\instance".</summary>
    public static string GetHost(string dataSource)
    {
        var value = dataSource.Trim();
        var colon = value.IndexOf(':');
        // A protocol prefix ("tcp:", "np:", "lpc:", "admin:") comes before the host. IPv6
        // literals also contain colons, so only treat short letter-only prefixes as protocols.
        if (colon > 0 && colon <= 5 && value[..colon].All(char.IsLetter))
        {
            var protocol = value[..colon].ToLowerInvariant();
            if (protocol != "tcp")
            {
                throw new ConnectionRejectedException($"Only TCP connections are allowed, not '{protocol}:'. {RunLocally}");
            }
            value = value[(colon + 1)..];
        }
        if (value.StartsWith('['))
        {
            var end = value.IndexOf(']');
            return end > 0 ? value[1..end] : value;
        }
        var cut = value.IndexOfAny(new[] { ',', '\\' });
        if (cut >= 0)
        {
            value = value[..cut];
        }
        value = value.Trim();
        if (value is "." or "(local)" || value.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase))
        {
            throw new ConnectionRejectedException($"Local servers are not allowed. {RunLocally}");
        }
        return value;
    }

    /// <summary>Loopback, private, link-local, shared, multicast and other non-public addresses.</summary>
    public static bool IsInternal(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }
        if (IPAddress.IsLoopback(address) || address.Equals(AzureWireServer))
        {
            return true;
        }
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = address.GetAddressBytes();
            return b[0] switch
            {
                0 or 10 or 127 => true,
                100 => b[1] >= 64 && b[1] <= 127,           // 100.64.0.0/10 shared (CGNAT)
                169 => b[1] == 254,                          // link-local, cloud metadata
                172 => b[1] >= 16 && b[1] <= 31,
                192 => (b[1] == 168) || (b[1] == 0 && b[2] == 0),
                198 => b[1] == 18 || b[1] == 19,             // benchmarking
                >= 224 => true,                              // multicast and reserved
                _ => false
            };
        }
        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            var b = address.GetAddressBytes();
            return address.Equals(IPAddress.IPv6None)
                || address.IsIPv6LinkLocal
                || address.IsIPv6SiteLocal
                || address.IsIPv6Multicast
                || (b[0] & 0xFE) == 0xFC;                    // fc00::/7 unique local
        }
        return true;
    }
}
