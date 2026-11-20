using System.Net;
using DMFitness.Tests.Integration.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenTelemetry;
using OpenTelemetry.Trace;

namespace DMFitness.Tests.Integration.Configuration;

// Measured with Microsoft.OpenTelemetry 1.2.0: a UseMicrosoftOpenTelemetry call with no exporter configured
// registers no TracerProvider, so TracerProvider alone cannot show that the distro was not called. Each call does
// register an IConfigureOptions<AzureMonitorOptions>, the distro's own options type, which nothing else in the host registers,
// so that is checked too.
public class TelemetryTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const string PlaceholderConnectionString =
		"InstrumentationKey=00000000-0000-0000-0000-000000000000;IngestionEndpoint=https://127.0.0.1:1/";

	[Fact]
	public async Task Start_WithoutConnectionString_ServesHealthAndRegistersNoTelemetry()
	{
		// Arrange
		using var client = factory.CreateClient();

		// Act
		using var response = await client.GetAsync(
			"/health",
			TestContext.Current.CancellationToken);

		var tracerProvider = factory.Services.GetService<TracerProvider>();
		var distroConfigurations = factory.Services.GetServices<IConfigureOptions<AzureMonitorOptions>>();

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		tracerProvider.Should().BeNull();
		distroConfigurations.Should().BeEmpty();
	}

	[Fact]
	public async Task Start_WithAzureMonitorConnectionString_RegistersTelemetry()
	{
		// Arrange
		await using var host = factory.WithWebHostBuilder(builder =>
			builder.UseSetting(
				"AzureMonitor:ConnectionString",
				PlaceholderConnectionString));

		// Act
		var tracerProvider = host.Services.GetService<TracerProvider>();
		var distroConfigurations = host.Services.GetServices<IConfigureOptions<AzureMonitorOptions>>();

		// Assert
		tracerProvider.Should().NotBeNull();
		distroConfigurations.Should().NotBeEmpty();
	}
}
