namespace DMFitness.Web.Common.Configuration;

/// <summary>
///		The client origins from "Cors:AllowedOrigins", read once at startup.
///		They are the CORS allow-list and the allow-list for a sign-in return URL.
/// </summary>
/// <param name="Values">
///		The configured origins, in configuration order.
/// </param>
public sealed record ClientOrigins(
	IReadOnlyList<string> Values)
{
	/// <summary>
	///		The configuration key of the origin list.
	/// </summary>
	public const string Key = "Cors:AllowedOrigins";

	/// <summary>
	///		Reads the origin list and refuses a wildcard entry, because the CORS policy sends credentials.
	/// </summary>
	/// <param name="configuration">
	///		The application configuration.
	/// </param>
	/// <returns>
	///		The origins, empty when none are configured.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	///		Thrown when <paramref name="configuration"/> is null.
	/// </exception>
	/// <exception cref="InvalidOperationException">
	///		Thrown when an entry is "*".
	/// </exception>
	public static ClientOrigins Read(IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(configuration);

		var origins = configuration
			.GetSection(Key)
			.Get<string[]>() ?? [];

		if (origins.Any(origin =>
			origin.Trim() == "*"))
		{
			throw new InvalidOperationException(
				$"The configuration value '{Key}' must list origins by name; '*' is refused because the API sends credentials.");
		}

		return new ClientOrigins(origins);
	}
}
