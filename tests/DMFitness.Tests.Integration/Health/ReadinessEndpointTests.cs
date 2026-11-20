using System.Net;
using System.Text.Json;
using DMFitness.Tests.Integration.Common;

namespace DMFitness.Tests.Integration.Health;

public class ReadinessEndpointTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task GetReadiness_WithUnreachableDatabase_ReturnsServiceUnavailableWithUnhealthyDatabaseCheck()
	{
		// Arrange
		using var client = factory.CreateClient();

		// Act
		using var response = await client.GetAsync(
			"/health/ready",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);

		using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

		body.RootElement.GetProperty("status").GetString().Should().Be("Unhealthy");

		var checks = body.RootElement
			.GetProperty("checks")
			.EnumerateArray()
			.Select(check =>
				(Name: check.GetProperty("name").GetString(), Status: check.GetProperty("status").GetString()))
			.ToList();

		checks.Should().Contain(("database", "Unhealthy"));
	}
}
