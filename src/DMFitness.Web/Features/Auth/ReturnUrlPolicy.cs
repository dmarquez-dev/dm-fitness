namespace DMFitness.Web.Features.Auth;

/// <summary>
///		Decides where the browser lands after sign-in.
///		A return URL is honoured only when it is an absolute http or https URL whose origin is one of the client origins.
/// </summary>
public static class ReturnUrlPolicy
{
	/// <summary>
	///		Returns <paramref name="returnUrl"/> when its scheme, host and port equal those of an entry of <paramref name="allowedOrigins"/>
	///		(case-insensitive, ignoring a trailing slash on the entry).
	///		Anything else, including a missing, relative or protocol-relative URL, is replaced by the first origin followed by "/", or "/" when there is none.
	/// </summary>
	/// <param name="returnUrl">
	///		The return URL the caller asked for.
	/// </param>
	/// <param name="allowedOrigins">
	///		The configured client origins.
	/// </param>
	/// <returns>
	///		The URL to land on.
	/// </returns>
	public static string Resolve(
		string? returnUrl,
		IReadOnlyList<string> allowedOrigins)
	{
		ArgumentNullException.ThrowIfNull(allowedOrigins);

		if (IsAllowed(
			returnUrl,
			allowedOrigins))
		{
			return returnUrl!;
		}

		return allowedOrigins.Count == 0
			? "/"
			: allowedOrigins[0].TrimEnd('/') + "/";
	}

	/// <summary>
	///		Checks a return URL against the client origins.
	/// </summary>
	/// <param name="returnUrl">
	///		The return URL the caller asked for.
	/// </param>
	/// <param name="allowedOrigins">
	///		The configured client origins.
	/// </param>
	/// <returns>
	///		True when the URL is absolute http or https and its origin is one of the client origins.
	/// </returns>
	private static bool IsAllowed(
		string? returnUrl,
		IReadOnlyList<string> allowedOrigins)
	{
		if (string.IsNullOrWhiteSpace(returnUrl)
			|| !Uri.TryCreate(
				returnUrl,
				UriKind.Absolute,
				out var target)
			|| !IsHttp(target))
		{
			return false;
		}

		return allowedOrigins.Any(origin =>
			Uri.TryCreate(
				origin.TrimEnd('/'),
				UriKind.Absolute,
				out var allowed)
			&& IsHttp(allowed)
			&& string.Equals(
				target.Scheme,
				allowed.Scheme,
				StringComparison.OrdinalIgnoreCase)
			&& string.Equals(
				target.Host,
				allowed.Host,
				StringComparison.OrdinalIgnoreCase)
			&& target.Port == allowed.Port);
	}

	/// <summary>
	///		Checks that a URI's scheme is http or https.
	/// </summary>
	/// <param name="uri">
	///		The absolute URI.
	/// </param>
	/// <returns>
	///		True for http and https.
	/// </returns>
	private static bool IsHttp(Uri uri) =>
		uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
}
