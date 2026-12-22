using DMFitness.Tests.Integration.Common;
using Microsoft.AspNetCore.Hosting;

namespace DMFitness.Tests.Integration.Configuration;

public class DmAuthAuthorityTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task Start_WithHttpDmAuthAuthority_ThrowsInvalidOperationExceptionRequiringHttps()
	{
		// Arrange
		await using var host = factory.WithWebHostBuilder(builder =>
			builder.UseSetting(
				"Authentication:DmAuth:Authority",
				"http://dm-auth.invalid"));

		// Act
		var act = () =>
			host.CreateClient();

		// Assert
		act.Should()
			.Throw<InvalidOperationException>()
			.WithMessage("*Authority must be an absolute URI whose scheme is https*");
	}
}
