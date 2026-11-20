using DMFitness.Tests.Integration.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DMFitness.Tests.Integration.Configuration;

public class StartupConfigurationTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task Start_WithEmptyConnectionString_ThrowsInvalidOperationException()
	{
		// Arrange
		await using var host = factory.WithWebHostBuilder(builder =>
			builder.UseSetting(
				"ConnectionStrings:FitnessDb",
				string.Empty));

		// Act
		var act = () =>
			host.CreateClient();

		// Assert
		act.Should()
			.Throw<InvalidOperationException>()
			.WithMessage("*ConnectionStrings:FitnessDb*");
	}

	[Fact]
	public void Start_WithFactorySettings_OverridesCommittedConfiguration()
	{
		// Arrange
		var configuration = factory.Services.GetRequiredService<IConfiguration>();

		// Act
		var connectionString = configuration.GetConnectionString("FitnessDb");
		var keyVaultRequired = configuration.GetValue<bool>("KeyVault:Required");

		// Assert
		connectionString.Should().Be(DMFitnessApiFactory.UnreachableConnectionString);
		keyVaultRequired.Should().BeFalse();
	}
}
