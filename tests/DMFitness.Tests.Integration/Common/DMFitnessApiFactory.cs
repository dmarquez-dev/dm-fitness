using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace DMFitness.Tests.Integration.Common;

/// <summary>
///		Hosts the Web API in memory for every integration test, with no reachable SQL Server and no Azure dependency.
///		Settings are supplied through <see cref="HostingAbstractionsWebHostBuilderExtensions.UseSetting"/> so that Program.cs sees them before it registers services.
/// </summary>
public class DMFitnessApiFactory
	: WebApplicationFactory<Program>
{
	/// <summary>
	///		A connection string to a server that refuses connections: TCP port 1 on the loopback address, with a one-second connect timeout and no retry.
	/// </summary>
	public const string UnreachableConnectionString =
		"Server=tcp:127.0.0.1,1;Database=DMFitness;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=1;ConnectRetryCount=0";

	/// <summary>
	///		Points the host at the unreachable database, turns the Key Vault requirement off and leaves telemetry unconfigured.
	/// </summary>
	/// <param name="builder">
	///		The web host builder to configure.
	/// </param>
	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		// The Azure Monitor exporter's own usage reporting reads these variables; they keep a test that configures telemetry off the network.
		Environment.SetEnvironmentVariable(
			"APPLICATIONINSIGHTS_STATSBEAT_DISABLED",
			"true");
		Environment.SetEnvironmentVariable(
			"APPLICATIONINSIGHTS_SDKSTATS_DISABLED",
			"true");

		builder.UseEnvironment(Environments.Development);

		builder.UseSetting(
			"ConnectionStrings:FitnessDb",
			UnreachableConnectionString);
		builder.UseSetting(
			"KeyVault:Required",
			"false");
		builder.UseSetting(
			"APPLICATIONINSIGHTS_CONNECTION_STRING",
			string.Empty);
		builder.UseSetting(
			"AzureMonitor:ConnectionString",
			string.Empty);
		builder.UseSetting(
			"AzureMonitor:EnableLiveMetrics",
			"false");
	}
}
