using DMFitness.Tests.Integration.Common;
using Microsoft.AspNetCore.Hosting;

namespace DMFitness.Tests.Integration.Configuration;

public class AuthenticationConfigurationTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Theory]
	[InlineData("Authentication:DmAuth:Authority")]
	[InlineData("Authentication:DmAuth:ClientId")]
	[InlineData("Authentication:DmAuth:ClientSecret")]
	public async Task Start_WithEmptyDmAuthSetting_ThrowsInvalidOperationExceptionNamingKey(string key)
	{
		// Arrange
		await using var host = factory.WithWebHostBuilder(builder =>
			builder.UseSetting(
				key,
				string.Empty));

		// Act
		var act = () =>
			host.CreateClient();

		// Assert
		act.Should()
			.Throw<InvalidOperationException>()
			.WithMessage($"*{key}*");
	}
}
