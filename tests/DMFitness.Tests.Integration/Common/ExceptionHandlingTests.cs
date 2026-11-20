using System.Net;
using System.Text.Json;
using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Features.Health.DTOs;
using Microsoft.Extensions.Hosting;
using NSubstitute.ExceptionExtensions;

namespace DMFitness.Tests.Integration.Common;

public class ExceptionHandlingTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const string SentinelDetail = "sentinel-detail-7f3a";

	[Fact]
	public async Task GetHealth_WhenRunnerThrowsInProduction_ReturnsProblemDetailsWithoutExceptionDetail()
	{
		// Arrange
		await using var host = factory.WithHealthCheckRunner(
			ThrowingRunner(),
			Environments.Production);

		using var client = host.CreateClient();

		// Act
		using var response = await client.GetAsync(
			"/health",
			TestContext.Current.CancellationToken);

		// Assert
		await AssertGenericProblemAsync(response);
	}

	[Fact]
	public async Task GetHealth_WhenRunnerThrowsInDevelopment_ReturnsProblemDetailsWithoutExceptionDetail()
	{
		// Arrange
		await using var host = factory.WithHealthCheckRunner(
			ThrowingRunner(),
			Environments.Development);

		using var client = host.CreateClient();

		// Act
		using var response = await client.GetAsync(
			"/health",
			TestContext.Current.CancellationToken);

		// Assert
		await AssertGenericProblemAsync(response);
	}

	private static IHealthCheckRunner ThrowingRunner()
	{
		var runner = Substitute.For<IHealthCheckRunner>();

		runner
			.RunAsync(
				Arg.Any<HealthScope>(),
				Arg.Any<CancellationToken>())
			.ThrowsAsync(new InvalidOperationException(SentinelDetail));

		return runner;
	}

	private static async Task AssertGenericProblemAsync(HttpResponseMessage response)
	{
		response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

		var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		using var body = JsonDocument.Parse(text);

		body.RootElement.GetProperty("status").GetInt32().Should().Be(500);
		body.RootElement.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();

		text.Should().NotContain(SentinelDetail);
		text.Should().NotContain(nameof(InvalidOperationException));
		text.Should().NotContain("   at ");
	}
}
