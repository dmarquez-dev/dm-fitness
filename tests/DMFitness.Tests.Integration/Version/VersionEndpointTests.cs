using System.Net;
using System.Reflection;
using System.Text.Json;
using DMFitness.Tests.Integration.Common;
using DMFitness.Web.Features.Version;

namespace DMFitness.Tests.Integration.Version;

public class VersionEndpointTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task GetVersion_WithoutSession_ReturnsOnlyTheInformationalVersionOfTheWebAssembly()
	{
		// Arrange
		var informationalVersion = typeof(VersionEndpoints).Assembly
			.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
			.InformationalVersion;

		using var client = factory.CreateCookielessClient();

		// Act
		using var response = await client.GetAsync(
			"/api/version",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");

		using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

		var properties = body.RootElement
			.EnumerateObject()
			.Select(property =>
				(property.Name, Value: property.Value.GetString()))
			.ToList();

		informationalVersion.Should().NotBeNullOrWhiteSpace();
		properties.Should().Equal(("version", informationalVersion));
	}
}
