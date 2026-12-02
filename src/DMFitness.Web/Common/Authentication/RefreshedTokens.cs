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
/// <param name="ExpiresIn">
///		The access token's lifetime in seconds, or null when the response carried none.
/// </param>
public sealed record RefreshedTokens(
	string AccessToken,
	string? RefreshToken,
	string? IdToken,
	int? ExpiresIn);
