namespace DMFitness.Web.Common.Authentication;

/// <summary>
///		The tokens DM Auth's token endpoint returned for a refresh token grant.
/// </summary>
/// <param name="AccessToken">
///		The new access token.
/// </param>
/// <param name="RefreshToken">
///		The rotated refresh token, or null when the response carried none.
/// </param>
/// <param name="IdToken">
///		The new ID token, or null when the response carried none.
/// </param>
/// <param name="ExpiresAt">
///		When the access token expires, fixed when the response was read so that every request that shares these tokens saves the same time.
/// </param>
public sealed record RefreshedTokens(
	string AccessToken,
	string? RefreshToken,
	string? IdToken,
	DateTimeOffset ExpiresAt);
