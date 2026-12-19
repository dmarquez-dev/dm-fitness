using System.Net;
using Microsoft.Extensions.Hosting;

namespace DMFitness.Tests.Integration.Common;

/// <summary>
///		Covers the Strict-Transport-Security header. The requests name a host other than localhost, because ASP.NET Core never sends the header for localhost.
/// </summary>
public class HstsTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const string HeaderName = "Strict-Transport-Security";

	private const string BaseAddress = "https://api.fitness.example";

	[Fact]
	public async Task GetHealth_OverHttpsInProduction_SendsStrictTransportSecurity()
	{
		// Arrange
		await using var host = factory.InEnvironment(Environments.Production);

		using var client = host.CreateBrowser(BaseAddress);

		// Act
		using var response = await client.GetAsync(
			"/health",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		HeaderValues(response).Should().Equal("max-age=63072000; includeSubDomains");
	}

	[Fact]
	public async Task GetHealth_OverHttpsInDevelopment_SendsNoStrictTransportSecurity()
	{
		// Arrange
		await using var host = factory.InEnvironment(Environments.Development);

		using var client = host.CreateBrowser(BaseAddress);

		// Act
		using var response = await client.GetAsync(
			"/health",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		HeaderValues(response).Should().BeEmpty();
	}

	private static IReadOnlyList<string> HeaderValues(HttpResponseMessage response) =>
		response.Headers.TryGetValues(
			HeaderName,
			out var values)
			? [.. values]
			: [];
}
