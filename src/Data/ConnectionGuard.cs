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
    // ActiveDirectoryServicePrincipal is not allowed: SqlClient hands the STS URL that the
    // server supplies to the sign-in provider without checking it, so a malicious server
    // could choose where the app sends HTTP requests (T3).
    private static readonly SqlAuthenticationMethod[] AllowedAuthentication =
    {
        SqlAuthenticationMethod.NotSpecified,
        SqlAuthenticationMethod.SqlPassword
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
        if (builder.Authentication == SqlAuthenticationMethod.ActiveDirectoryServicePrincipal)
        {
            throw new ConnectionRejectedException($"Authentication={builder.Authentication} is not allowed. Use a SQL login.");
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

        var (host, suffix) = ParseDataSource(builder.DataSource);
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

        // Connect to the address that was just checked. Handing SqlClient the name would make
        // it look the name up again, and a DNS server that answers the second lookup with a
        // private address (DNS rebinding) would get past the check above. The certificate is
        // still checked against the name. Azure SQL host names are the exception: Microsoft
        // controls their DNS, and the Azure SQL gateway needs the name to route the login.
        if (!IPAddress.TryParse(host, out _) && !IsAzureSqlHost(host))
        {
            builder.DataSource = PinDataSource(SelectAddress(addresses), suffix);
            if (string.IsNullOrEmpty(builder.HostNameInCertificate))
            {
                builder.HostNameInCertificate = host;
            }
        }

        builder.ConnectTimeout = Math.Clamp(builder.ConnectTimeout, 1, 30);
        return builder.ConnectionString;
    }

    private static readonly string[] AzureSqlSuffixes =
    {
        ".database.windows.net",
        ".database.usgovcloudapi.net",
        ".database.chinacloudapi.cn",
        ".sql.azuresynapse.net"
    };

    /// <summary>Azure SQL logical servers, whose DNS only Microsoft controls.</summary>
    public static bool IsAzureSqlHost(string host) =>
        AzureSqlSuffixes.Any(suffix => host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && host.Length > suffix.Length);

    /// <summary>Prefers IPv4, because SqlClient handles IPv4 literals in every connection mode.</summary>
    public static IPAddress SelectAddress(IReadOnlyList<IPAddress> addresses)
    {
        var address = addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork) ?? addresses[0];
        return address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
    }

    /// <summary>A Data Source for the address, keeping the port (",1433") or instance ("\\SQLEXPRESS") from the original.</summary>
    public static string PinDataSource(IPAddress address, string suffix) => $"tcp:{address}{suffix}";

    /// <summary>The host name in a Data Source such as "tcp:server.example.com,1433" or "server\instance".</summary>
    public static string GetHost(string dataSource) => ParseDataSource(dataSource).Host;

    /// <summary>
    /// Splits a Data Source into the host and the suffix (",port" or "\\instance"), without the
    /// protocol prefix. Rejects non-TCP protocols and local servers.
    /// </summary>
    public static (string Host, string Suffix) ParseDataSource(string dataSource)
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
        string host, rest;
        if (value.StartsWith('['))
        {
            var end = value.IndexOf(']');
            (host, rest) = end > 0 ? (value[1..end], value[(end + 1)..]) : (value, "");
        }
        else
        {
            var cut = value.IndexOfAny(new[] { ',', '\\' });
            (host, rest) = cut >= 0 ? (value[..cut], value[cut..]) : (value, "");
        }
        host = host.Trim();
        if (host is "." or "(local)" || host.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase))
        {
            throw new ConnectionRejectedException($"Local servers are not allowed. {RunLocally}");
        }
        return (host, rest.Trim());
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
