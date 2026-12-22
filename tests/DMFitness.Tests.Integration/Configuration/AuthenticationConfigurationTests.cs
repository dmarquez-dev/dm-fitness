using DMFitness.Tests.Integration.Common;
using Microsoft.AspNetCore.Hosting;

namespace DMFitness.Tests.Integration.Configuration;

public class AuthenticationConfigurationTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Theory]
	[InlineData(
		"Authentication:DmAuth:Authority",
		"Authority")]
	[InlineData(
		"Authentication:DmAuth:ClientId",
		"ClientId")]
	[InlineData(
		"Authentication:DmAuth:ClientSecret",
		"ClientSecret")]
	public async Task Start_WithEmptyDmAuthSetting_ThrowsInvalidOperationExceptionNamingTheSetting(
		string key,
		string settingName)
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
			.WithMessage($"*DM Auth setting {settingName}*");
	}
}
