using Azure.Core;
using Azure.Identity;
using Microsoft.AspNetCore.DataProtection;

namespace DMFitness.Web.Common.Configuration;

/// <summary>
///		Bootstraps Azure Key Vault as a configuration source and as the protection of the Data Protection keys, per ADR-008.
/// </summary>
public static class KeyVaultConfiguration
{
	private const string RequiredKey = "KeyVault:Required";

	private const string UriKey = "KeyVault:Uri";

	private const string DataProtectionKeyIdKey = "KeyVault:DataProtectionKeyId";

	/// <summary>
	///		Adds an Azure Key Vault source to <paramref name="configurationBuilder"/> when "KeyVault:Uri" is set in <paramref name="configuration"/>.
	///		When "KeyVault:Uri" is absent, it adds nothing, unless "KeyVault:Required" is true, in which case it throws.
	///		The credential is the one <see cref="CreateCredential"/> chooses.
	/// </summary>
	/// <param name="configurationBuilder">
	///		The builder the vault source is added to.
	/// </param>
	/// <param name="configuration">
	///		The configuration that holds "KeyVault:Required" and "KeyVault:Uri".
	/// </param>
	/// <param name="environment">
	///		The host environment, which selects the credential.
	/// </param>
	/// <returns>
	///		The configuration builder, for chaining.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	///		Thrown when any argument is null.
	/// </exception>
	/// <exception cref="InvalidOperationException">
	///		Thrown when "KeyVault:Required" is true and "KeyVault:Uri" is absent, or when "KeyVault:Uri" is not an absolute URI.
	/// </exception>
	public static IConfigurationBuilder AddKeyVaultIfConfigured(
		this IConfigurationBuilder configurationBuilder,
		IConfiguration configuration,
		IHostEnvironment environment)
	{
		ArgumentNullException.ThrowIfNull(configurationBuilder);
		ArgumentNullException.ThrowIfNull(configuration);
		ArgumentNullException.ThrowIfNull(environment);

		var keyVaultRequired = configuration.GetValue<bool>(RequiredKey);
		var keyVaultUri = configuration[UriKey];

		if (string.IsNullOrWhiteSpace(keyVaultUri))
		{
			if (keyVaultRequired)
			{
				throw new InvalidOperationException(
					$"The configuration value '{UriKey}' is required because '{RequiredKey}' is true, but it is not configured.");
			}

			return configurationBuilder;
		}

		if (!Uri.TryCreate(
			keyVaultUri,
			UriKind.Absolute,
			out var vaultUri))
		{
			throw new InvalidOperationException(
				$"The configuration value '{UriKey}' is not an absolute URI.");
		}

		return configurationBuilder.AddAzureKeyVault(
			vaultUri,
			CreateCredential(environment));
	}

	/// <summary>
	///		Encrypts the stored Data Protection keys with the Key Vault key that "KeyVault:DataProtectionKeyId" names.
	///		When that value is missing, empty or whitespace, the keys are stored unencrypted, unless "KeyVault:Required" is true, in which case it throws.
	///		No call is made to Key Vault here; the first one happens when a key is written or read.
	/// </summary>
	/// <param name="services">
	///		The service collection to register into.
	/// </param>
	/// <param name="configuration">
	///		The configuration that holds "KeyVault:Required" and "KeyVault:DataProtectionKeyId".
	/// </param>
	/// <param name="environment">
	///		The host environment, which selects the credential.
	/// </param>
	/// <returns>
	///		The service collection, for chaining.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	///		Thrown when any argument is null.
	/// </exception>
	/// <exception cref="InvalidOperationException">
	///		Thrown when "KeyVault:Required" is true and "KeyVault:DataProtectionKeyId" is absent, or when "KeyVault:DataProtectionKeyId" is not an absolute https URI.
	/// </exception>
	public static IServiceCollection AddDataProtectionKeyEncryption(
		this IServiceCollection services,
		IConfiguration configuration,
		IHostEnvironment environment)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);
		ArgumentNullException.ThrowIfNull(environment);

		var keyVaultRequired = configuration.GetValue<bool>(RequiredKey);
		var dataProtectionKeyId = configuration[DataProtectionKeyIdKey];

		if (string.IsNullOrWhiteSpace(dataProtectionKeyId))
		{
			if (keyVaultRequired)
			{
				throw new InvalidOperationException(
					$"The configuration value '{DataProtectionKeyIdKey}' is required because '{RequiredKey}' is true, but it is not configured.");
			}

			return services;
		}

		if (!Uri.TryCreate(
			dataProtectionKeyId,
			UriKind.Absolute,
			out var keyIdentifier)
			|| keyIdentifier.Scheme != Uri.UriSchemeHttps)
		{
			throw new InvalidOperationException(
				$"The configuration value '{DataProtectionKeyIdKey}' is not an absolute https URI.");
		}

		services
			.AddDataProtection()
			.ProtectKeysWithAzureKeyVault(
				keyIdentifier,
				CreateCredential(environment));

		return services;
	}

	/// <summary>
	///		Creates the credential for every call to Key Vault, per ADR-008.
	/// </summary>
	/// <param name="environment">
	///		The host environment, which selects the credential.
	/// </param>
	/// <returns>
	///		A <see cref="DefaultAzureCredential"/> in Development and a system-assigned <see cref="ManagedIdentityCredential"/> in every other environment.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	///		Thrown when <paramref name="environment"/> is null.
	/// </exception>
	public static TokenCredential CreateCredential(IHostEnvironment environment)
	{
		ArgumentNullException.ThrowIfNull(environment);

		return environment.IsDevelopment()
			? new DefaultAzureCredential()
			: new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned);
	}
}
