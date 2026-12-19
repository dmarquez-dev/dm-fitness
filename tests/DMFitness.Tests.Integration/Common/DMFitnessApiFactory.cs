using DMFitness.Web.Common.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace DMFitness.Tests.Integration.Common;

/// <summary>
///		Hosts the Web API in memory for every integration test, with no reachable SQL Server, no Azure dependency and no reachable DM Auth.
///		DM Auth is configured at an ".invalid" authority with a static OpenID Connect configuration, and its endpoints are answered by <see cref="DmAuthStub"/>.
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
	///		Gets a value indicating whether the host keeps its Data Protection keys in memory instead of in its database, which is unreachable here.
	/// </summary>
	protected virtual bool KeepsDataProtectionKeysInMemory =>
		true;

	/// <summary>
	///		Points the host at the unreachable database, turns the Key Vault requirement off, leaves telemetry unconfigured and stubs DM Auth.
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

		builder.UseSetting(
			DmAuthSettings.AuthorityKey,
			DmAuthStub.Authority);
		builder.UseSetting(
			DmAuthSettings.ClientIdKey,
			DmAuthStub.ClientId);
		builder.UseSetting(
			DmAuthSettings.ClientSecretKey,
			DmAuthStub.ClientSecret);

		builder.ConfigureTestServices(services =>
		{
			// A static configuration replaces discovery, so the handler never fetches DM Auth's metadata.
			services.PostConfigure<OpenIdConnectOptions>(
				OpenIdConnectDefaults.AuthenticationScheme,
				options =>
				{
					var configuration = DmAuthStub.CreateConfiguration();

					options.Configuration = configuration;
					options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
				});

			// Every call the API makes to DM Auth (code exchange, refresh, revocation) goes through this named client, so the stub answers all of them.
			services
				.AddHttpClient(DmAuthTokenClient.HttpClientName)
				.ConfigurePrimaryHttpMessageHandler(() =>
					new DmAuthStub());

			if (KeepsDataProtectionKeysInMemory)
			{
				services.PostConfigure<KeyManagementOptions>(options =>
					options.XmlRepository = new InMemoryXmlRepository());
			}
		});
	}
}
