using Azure.Core;
using Azure.Identity;

namespace DMFitness.Web.Common.Configuration;

/// <summary>
///		Bootstraps Azure Key Vault as a configuration source, per ADR-008.
/// </summary>
public static class KeyVaultConfiguration
{
	private const string RequiredKey = "KeyVault:Required";

	private const string UriKey = "KeyVault:Uri";

	/// <summary>
	///		Adds an Azure Key Vault source to <paramref name="configurationBuilder"/> when "KeyVault:Uri" is set in <paramref name="configuration"/>.
	///		When "KeyVault:Uri" is absent, it adds nothing, unless "KeyVault:Required" is true, in which case it throws.
	///		The credential is <see cref="DefaultAzureCredential"/> in Development and a system-assigned <see cref="ManagedIdentityCredential"/> in every other environment.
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

		TokenCredential credential = environment.IsDevelopment()
			? new DefaultAzureCredential()
			: new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned);

		return configurationBuilder.AddAzureKeyVault(
			vaultUri,
			credential);
	}
}
