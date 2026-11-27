using System.Net;

namespace DBAnonymizer.Tests;

public class ConnectionGuardTests
{
    private static readonly AnonymizerOptions Restricted = new() { RestrictConnections = true };
    private static readonly AnonymizerOptions Open = new() { RestrictConnections = false };

    private static Task<string> Prepare(string connectionString, AnonymizerOptions? options = null) =>
        ConnectionGuard.PrepareAsync(connectionString, options ?? Restricted, TestContext.Current.CancellationToken);

    [Theory]
    [InlineData("Server=8.8.8.8;User ID=sa;Password=x")]
    [InlineData("Server=tcp:8.8.8.8,1433;User ID=sa;Password=x")]
    [InlineData("Data Source=8.8.8.8\\SQLEXPRESS;User ID=sa;Password=x;Authentication=SqlPassword")]
    public async Task Allows_sql_logins_to_public_addresses(string connectionString)
    {
        var prepared = await Prepare(connectionString);
        Assert.Contains("8.8.8.8", prepared);
    }

    [Theory]
    [InlineData("Server=10.0.0.5;User ID=sa;Password=x", "private")]
    [InlineData("Server=192.168.1.10;User ID=sa;Password=x", "private")]
    [InlineData("Server=172.20.0.1;User ID=sa;Password=x", "private")]
    [InlineData("Server=127.0.0.1;User ID=sa;Password=x", "private")]
    [InlineData("Server=169.254.169.254;User ID=sa;Password=x", "private")]
    [InlineData("Server=168.63.129.16;User ID=sa;Password=x", "private")]
    [InlineData("Server=100.64.0.1;User ID=sa;Password=x", "private")]
    [InlineData("Server=tcp:[::1],1433;User ID=sa;Password=x", "private")]
    [InlineData("Server=localhost;User ID=sa;Password=x", "private")]
    [InlineData("Server=.;User ID=sa;Password=x", "Local servers")]
    [InlineData("Server=(localdb)\\MSSQLLocalDB;User ID=sa;Password=x", "Local servers")]
    [InlineData("Server=np:\\\\host\\pipe\\sql\\query;User ID=sa;Password=x", "Only TCP")]
    [InlineData("Server=8.8.8.8;Integrated Security=true", "Integrated Security")]
    [InlineData("Server=8.8.8.8;Authentication=Active Directory Default", "not allowed")]
    [InlineData("Server=8.8.8.8;Authentication=Active Directory Managed Identity", "not allowed")]
    [InlineData("Server=sql.example.invalid;Authentication=ActiveDirectoryServicePrincipal;User ID=app-id;Password=secret", "not allowed")]
    [InlineData("Server=sql.example.invalid;Authentication=Active Directory Service Principal;User ID=app-id;Password=secret", "not allowed")]
    [InlineData("Server=8.8.8.8;Password=x", "user name")]
    [InlineData("Server=8.8.8.8;User ID=sa;Password=x;AttachDBFilename=C:\\x.mdf", "AttachDBFilename")]
    [InlineData("Server=8.8.8.8;User ID=sa;Password=x;Failover Partner=10.0.0.1", "Failover Partner")]
    [InlineData("this is not a connection string", "not valid")]
    [InlineData("User ID=sa;Password=x", "no server")]
    public async Task Rejects_what_the_hosted_version_must_not_do(string connectionString, string reason)
    {
        var e = await Assert.ThrowsAsync<ConnectionRejectedException>(() => Prepare(connectionString));
        Assert.Contains(reason, e.Message);
    }

    [Fact]
    public async Task Service_principal_rejection_does_not_suggest_running_locally()
    {
        var e = await Assert.ThrowsAsync<ConnectionRejectedException>(
            () => Prepare("Server=sql.example.invalid;Authentication=ActiveDirectoryServicePrincipal;User ID=app-id;Password=secret"));
        Assert.Contains("Use a SQL login.", e.Message);
        Assert.DoesNotContain("Run the application locally", e.Message);
    }

    [Fact]
    public async Task Caps_the_connect_timeout()
    {
        var prepared = await Prepare("Server=8.8.8.8;User ID=sa;Password=x;Connect Timeout=600");
        Assert.Equal(30, new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(prepared).ConnectTimeout);
    }

    [Theory]
    [InlineData("Server=(localdb)\\MSSQLLocalDB;Integrated Security=true")]
    [InlineData("Server=10.0.0.5;Integrated Security=true")]
    [InlineData("Server=10.0.0.5;Authentication=ActiveDirectoryServicePrincipal;User ID=app-id;Password=secret")]
    public async Task Allows_everything_when_not_restricted(string connectionString)
    {
        await Prepare(connectionString, Open);
    }

    [Theory]
    [InlineData("tcp:db.example.com,1433", "db.example.com", ",1433")]
    [InlineData("db.example.com\\SQLEXPRESS", "db.example.com", "\\SQLEXPRESS")]
    [InlineData("db.example.com", "db.example.com", "")]
    [InlineData("tcp:[2001:db8::1],1433", "2001:db8::1", ",1433")]
    public void ParseDataSource_splits_host_and_suffix(string dataSource, string host, string suffix) =>
        Assert.Equal((host, suffix), ConnectionGuard.ParseDataSource(dataSource));

    [Theory]
    [InlineData("myserver.database.windows.net", true)]
    [InlineData("MyServer.Database.Windows.Net", true)]
    [InlineData("myserver.database.usgovcloudapi.net", true)]
    [InlineData("database.windows.net", false)]
    [InlineData("myserver.database.windows.net.evil.example", false)]
    [InlineData("evildatabase.windows.net", false)]
    public void IsAzureSqlHost_only_matches_azure_sql_names(string host, bool expected) =>
        Assert.Equal(expected, ConnectionGuard.IsAzureSqlHost(host));

    [Fact]
    public void Pinned_data_source_keeps_port_and_instance_and_prefers_ipv4()
    {
        var addresses = new[] { IPAddress.Parse("2001:4860:4860::8888"), IPAddress.Parse("8.8.8.8") };
        Assert.Equal("tcp:8.8.8.8,1433", ConnectionGuard.PinDataSource(ConnectionGuard.SelectAddress(addresses), ",1433"));
        Assert.Equal("tcp:8.8.8.8\\SQLEXPRESS", ConnectionGuard.PinDataSource(IPAddress.Parse("8.8.8.8"), "\\SQLEXPRESS"));
        Assert.Equal("tcp:2001:4860:4860::8888", ConnectionGuard.PinDataSource(ConnectionGuard.SelectAddress(new[] { addresses[0] }), ""));
    }

    [Fact]
    public async Task Host_names_are_resolved_once_and_the_checked_address_is_used()
    {
        string prepared;
        try
        {
            prepared = await Prepare("Server=tcp:dns.google,1433;User ID=sa;Password=x");
        }
        catch (ConnectionRejectedException e) when (e.Message.StartsWith("Could not find"))
        {
            Assert.Skip("No DNS available.");
            return;
        }
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(prepared);
        // SqlClient gets the address, so it can't be handed a different one by a second lookup.
        Assert.Matches(@"^tcp:8\.8\.(8\.8|4\.4),1433$", builder.DataSource);
        Assert.Equal("dns.google", builder.HostNameInCertificate);
    }

    [Fact]
    public async Task Ip_addresses_are_used_as_given()
    {
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(await Prepare("Server=8.8.8.8,1433;User ID=sa;Password=x"));
        Assert.Equal("8.8.8.8,1433", builder.DataSource);
        Assert.Equal("", builder.HostNameInCertificate);
    }

    [Theory]
    [InlineData("8.8.8.8", false)]
    [InlineData("20.50.1.1", false)]
    [InlineData("2001:4860:4860::8888", false)]
    [InlineData("0.0.0.0", true)]
    [InlineData("224.0.0.1", true)]
    [InlineData("198.18.0.1", true)]
    [InlineData("192.0.0.8", true)]
    [InlineData("fe80::1", true)]
    [InlineData("fd00::1", true)]
    [InlineData("::", true)]
    [InlineData("::ffff:10.0.0.1", true)]
    public void IsInternal_classifies_addresses(string address, bool expected) =>
        Assert.Equal(expected, ConnectionGuard.IsInternal(IPAddress.Parse(address)));
}
