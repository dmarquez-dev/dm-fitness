namespace DMFitness.Application.Features.Auth.Queries.GetCurrentUser;

/// <summary>
///		The user signed in to the current request.
/// </summary>
/// <param name="Sub">
///		The user's "sub" claim from DM Auth's ID token.
/// </param>
/// <param name="Name">
///		The user's "name" claim, or null when the user has no display name.
/// </param>
/// <param name="Email">
///		The user's "email" claim, or null when the user has none.
/// </param>
public record CurrentUserDto(
	string Sub,
	string? Name,
	string? Email);
