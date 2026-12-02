namespace DMFitness.Web.Common.Authentication;

/// <summary>
///		The DM Auth client settings, read once at startup from "Authentication:DmAuth" and validated there.
/// </summary>
/// <param name="Authority">
///		The absolute URI of DM Auth.
/// </param>
/// <param name="ClientId">
///		The client id DM Auth generated when the confidential client was registered.
/// </param>
/// <param name="ClientSecret">
///		The confidential client's secret, which is never committed.
/// </param>
public sealed record DmAuthSettings(
	Uri Authority,
	string ClientId,
	string ClientSecret)
{
	/// <summary>
	///		The configuration key of the authority.
	/// </summary>
	public const string AuthorityKey = "Authentication:DmAuth:Authority";

	/// <summary>
	///		The configuration key of the client id.
	/// </summary>
	public const string ClientIdKey = "Authentication:DmAuth:ClientId";

	/// <summary>
	///		The configuration key of the client secret.
	/// </summary>
	public const string ClientSecretKey = "Authentication:DmAuth:ClientSecret";

	/// <summary>
	///		Reads and validates the DM Auth settings.
	///		Every host must supply all three keys, so a missing value fails startup rather than the first sign-in.
	/// </summary>
	/// <param name="configuration">
	///		The application configuration.
	/// </param>
	/// <returns>
	///		The validated settings.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	///		Thrown when <paramref name="configuration"/> is null.
	/// </exception>
	/// <exception cref="InvalidOperationException">
	///		Thrown when any of the three keys is missing, empty or whitespace, or when the authority is not an absolute http or https URI.
	///		The message names the key.
	/// </exception>
	public static DmAuthSettings Read(IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(configuration);

		var authorityValue = Require(
			configuration,
			AuthorityKey);

		var clientId = Require(
			configuration,
			ClientIdKey);

		var clientSecret = Require(
			configuration,
			ClientSecretKey);

		if (!Uri.TryCreate(
			authorityValue,
			UriKind.Absolute,
			out var authority)
			|| (authority.Scheme != Uri.UriSchemeHttps && authority.Scheme != Uri.UriSchemeHttp))
		{
			throw new InvalidOperationException(
				$"The configuration value '{AuthorityKey}' is not an absolute http or https URI.");
		}

		return new DmAuthSettings(
			authority,
			clientId,
			clientSecret);
	}

	/// <summary>
	///		Reads one required value.
	/// </summary>
	/// <param name="configuration">
	///		The application configuration.
	/// </param>
	/// <param name="key">
	///		The full key of the value.
	/// </param>
	/// <returns>
	///		The value, which is neither empty nor whitespace.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the value is missing, empty or whitespace.
	/// </exception>
	private static string Require(
		IConfiguration configuration,
		string key)
	{
		var value = configuration[key];

		if (string.IsNullOrWhiteSpace(value))
		{
			throw new InvalidOperationException(
				$"The configuration value '{key}' is missing or empty.");
		}

		return value;
	}
}
