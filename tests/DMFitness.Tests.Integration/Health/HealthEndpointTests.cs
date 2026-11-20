using System.Net;
using System.Text.Json;
using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Features.Health.DTOs;
using DMFitness.Tests.Integration.Common;
using Microsoft.Extensions.Hosting;

namespace DMFitness.Tests.Integration.Health;

public class HealthEndpointTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task GetHealth_WithRegisteredChecks_ReturnsHealthyWithNoChecks()
	{
		// Arrange
		using var client = factory.CreateClient();

		// Act
		using var response = await client.GetAsync(
			"/health",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");

		using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

		body.RootElement.GetProperty("status").GetString().Should().Be("Healthy");
		body.RootElement.GetProperty("checks").ValueKind.Should().Be(JsonValueKind.Array);
		body.RootElement.GetProperty("checks").GetArrayLength().Should().Be(0);
	}

	[Fact]
	public async Task GetHealth_WithUnhealthyLiveCheck_ReturnsServiceUnavailableWithThatCheck()
	{
		// Arrange
		var runner = Substitute.For<IHealthCheckRunner>();

		runner
			.RunAsync(
				HealthScope.Live,
				Arg.Any<CancellationToken>())
			.Returns((IReadOnlyList<HealthCheckDto>)[
				new HealthCheckDto(
					"probe",
					HealthState.Unhealthy)
			]);

		await using var host = factory.WithHealthCheckRunner(
			runner,
			Environments.Development);

		using var client = host.CreateClient();

		// Act
		using var response = await client.GetAsync(
			"/health",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");

		using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

		body.RootElement.GetProperty("status").GetString().Should().Be("Unhealthy");
		body.RootElement.GetProperty("checks").GetRawText().Should().Be("""[{"name":"probe","status":"Unhealthy"}]""");
	}
}
