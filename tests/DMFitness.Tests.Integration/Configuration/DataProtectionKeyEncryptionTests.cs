using Azure.Identity;
using DMFitness.Tests.Integration.Common;
using DMFitness.Web.Common.Configuration;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DMFitness.Tests.Integration.Configuration;

/// <summary>
///		Covers "KeyVault:DataProtectionKeyId". Only the options are read, so no test here calls Key Vault.
/// </summary>
public class DataProtectionKeyEncryptionTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const string KeyIdKey = "KeyVault:DataProtectionKeyId";

	[Theory]
	[InlineData("true")]
	[InlineData("false")]
	public void AddDataProtectionKeyEncryption_WithHttpsKeyId_ConfiguresKeyVaultEncryptor(string keyVaultRequired)
	{
		// Arrange
		var settings = Settings(
			keyVaultRequired,
			"https://example.vault.azure.net/keys/dataprotection");

		// Act
		var options = KeyManagementOptionsFor(settings);

		// Assert
		options.XmlEncryptor.Should().NotBeNull();
		options.XmlEncryptor!.GetType().Name.Should().Be("AzureKeyVaultXmlEncryptor");
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void AddDataProtectionKeyEncryption_WhenRequiredWithoutKeyId_ThrowsInvalidOperationExceptionNamingKey(string? keyId)
	{
		// Arrange
		var settings = Settings(
			"true",
			keyId);

		// Act
		var act = () =>
			KeyManagementOptionsFor(settings);

		// Assert
		act.Should()
			.Throw<InvalidOperationException>()
			.WithMessage($"*{KeyIdKey}*");
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void AddDataProtectionKeyEncryption_WhenNotRequiredWithoutKeyId_ConfiguresNoEncryptor(string? keyId)
	{
		// Arrange
		var settings = Settings(
			"false",
			keyId);

		// Act
		var options = KeyManagementOptionsFor(settings);

		// Assert
		options.XmlEncryptor.Should().BeNull();
	}

	[Theory]
	[InlineData("true", "dataprotection")]
	[InlineData("true", "http://example.vault.azure.net/keys/dataprotection")]
	[InlineData("false", "dataprotection")]
	[InlineData("false", "http://example.vault.azure.net/keys/dataprotection")]
	public void AddDataProtectionKeyEncryption_WithKeyIdThatIsNotHttpsUri_ThrowsInvalidOperationExceptionNamingKey(
		string keyVaultRequired,
		string keyId)
	{
		// Arrange
		var settings = Settings(
			keyVaultRequired,
			keyId);

		// Act
		var act = () =>
			KeyManagementOptionsFor(settings);

		// Assert
		act.Should()
			.Throw<InvalidOperationException>()
			.WithMessage($"*{KeyIdKey}*");
	}

	[Fact]
	public async Task Start_InProductionWithKeyIdThatIsNotHttpsUri_ThrowsInvalidOperationExceptionNamingKey()
	{
		// Arrange
		await using var host = factory.WithWebHostBuilder(builder =>
		{
			builder.UseEnvironment(Environments.Production);

			builder.UseSetting(
				KeyIdKey,
				"dataprotection");
		});

		// Act
		var act = () =>
			host.CreateClient();

		// Assert
		act.Should()
			.Throw<InvalidOperationException>()
			.WithMessage($"*{KeyIdKey}*");
	}

	[Fact]
	public void CreateCredential_InDevelopment_ReturnsDefaultAzureCredential()
	{
		// Act
		var credential = KeyVaultConfiguration.CreateCredential(HostEnvironment(Environments.Development));

		// Assert
		credential.Should().BeOfType<DefaultAzureCredential>();
	}

	[Fact]
	public void CreateCredential_InProduction_ReturnsManagedIdentityCredential()
	{
		// Act
		var credential = KeyVaultConfiguration.CreateCredential(HostEnvironment(Environments.Production));

		// Assert
		credential.Should().BeOfType<ManagedIdentityCredential>();
	}

	private static KeyManagementOptions KeyManagementOptionsFor(IConfiguration settings)
	{
		var services = new ServiceCollection();

		services.AddLogging();
		services.AddDataProtection();

		services.AddDataProtectionKeyEncryption(
			settings,
			HostEnvironment(Environments.Production));

		using var provider = services.BuildServiceProvider();

		return provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value;
	}

	private static IConfiguration Settings(
		string keyVaultRequired,
		string? keyId) =>
			new ConfigurationBuilder()
				.AddInMemoryCollection(new Dictionary<string, string?>
				{
					["KeyVault:Required"] = keyVaultRequired,
					[KeyIdKey] = keyId
				})
				.Build();

	private static IHostEnvironment HostEnvironment(string environmentName)
	{
		var environment = Substitute.For<IHostEnvironment>();

		environment.EnvironmentName.Returns(environmentName);

		return environment;
	}
}
