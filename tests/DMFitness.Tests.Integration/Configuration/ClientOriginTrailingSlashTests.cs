using DMFitness.Tests.Integration.Common;
using Microsoft.AspNetCore.Hosting;

namespace DMFitness.Tests.Integration.Configuration;

public class ClientOriginTrailingSlashTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task Start_WithTrailingSlashOnClientOrigin_ThrowsInvalidOperationExceptionNamingAllowedReturnOriginsEntry()
	{
		// Arrange
		await using var host = factory.WithWebHostBuilder(builder =>
			builder.UseSetting(
				"Cors:AllowedOrigins:0",
				"http://localhost:5173/"));

		// Act
		var act = () =>
			host.CreateClient();

		// Assert
		act.Should()
			.Throw<InvalidOperationException>()
			.WithMessage("*AllowedReturnOrigins has an invalid entry at index 0*");
	}
}
