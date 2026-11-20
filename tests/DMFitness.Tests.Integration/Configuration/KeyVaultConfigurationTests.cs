using Azure.Extensions.AspNetCore.Configuration.Secrets;
using DMFitness.Tests.Integration.Common;
using DMFitness.Web.Common.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DMFitness.Tests.Integration.Configuration;

public class KeyVaultConfigurationTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public void Start_InDevelopmentWithoutKeyVaultUri_AddsNoKeyVaultProvider()
	{
		// Arrange
		var configuration = (IConfigurationRoot)factory.Services.GetRequiredService<IConfiguration>();

		// Act
		var keyVaultProviders = configuration.Providers
			.OfType<AzureKeyVaultConfigurationProvider>()
			.ToList();

		// Assert
		configuration.Providers.Should().NotBeEmpty();
		keyVaultProviders.Should().BeEmpty();
	}

	[Fact]
	public void AddKeyVaultIfConfigured_WhenRequiredWithoutUri_ThrowsInvalidOperationException()
	{
		// Arrange
		var builder = new ConfigurationBuilder();

		var settings = Settings(new Dictionary<string, string?>
		{
			["KeyVault:Required"] = "true"
		});

		// Act
		var act = () =>
			builder.AddKeyVaultIfConfigured(
				settings,
				HostEnvironment(Environments.Development));

		// Assert
		act.Should()
			.Throw<InvalidOperationException>()
			.WithMessage("*KeyVault:Uri*");
	}

	[Fact]
	public void AddKeyVaultIfConfigured_WhenNotRequiredWithoutUri_AddsNoSource()
	{
		// Arrange
		var builder = new ConfigurationBuilder();

		var settings = Settings(new Dictionary<string, string?>
		{
			["KeyVault:Required"] = "false"
		});

		// Act
		builder.AddKeyVaultIfConfigured(
			settings,
			HostEnvironment(Environments.Production));

		// Assert
		builder.Sources.Should().BeEmpty();
	}

	[Fact]
	public void AddKeyVaultIfConfigured_WithUri_AddsKeyVaultSourceWithoutBuilding()
	{
		// Arrange
		var builder = new ConfigurationBuilder();

		var settings = Settings(new Dictionary<string, string?>
		{
			["KeyVault:Required"] = "false",
			["KeyVault:Uri"] = "https://example.vault.azure.net/"
		});

		// Act
		builder.AddKeyVaultIfConfigured(
			settings,
			HostEnvironment(Environments.Development));

		// Assert
		builder.Sources.Should().ContainSingle(source =>
			source is AzureKeyVaultConfigurationSource);
	}

	private static IConfiguration Settings(Dictionary<string, string?> values) =>
		new ConfigurationBuilder()
			.AddInMemoryCollection(values)
			.Build();

	private static IHostEnvironment HostEnvironment(string environmentName)
	{
		var environment = Substitute.For<IHostEnvironment>();

		environment.EnvironmentName.Returns(environmentName);

		return environment;
	}
}
