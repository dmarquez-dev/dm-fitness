namespace DMFitness.Application.Common.Interfaces;

/// <summary>
///		Describes the user signed in to the current request.
///		Its members never throw, and return null outside an HTTP request.
/// </summary>
public interface ICurrentUser
{
	/// <summary>
	///		Gets the signed-in user's "sub" claim from DM Auth's ID token.
	///		It is null when the request has no signed-in user.
	/// </summary>
	string? Subject { get; }

	/// <summary>
	///		Gets the signed-in user's "name" claim.
	///		It is null when the claim is absent.
	/// </summary>
	string? Name { get; }

	/// <summary>
	///		Gets the signed-in user's "email" claim.
	///		It is null when the claim is absent.
	/// </summary>
	string? Email { get; }
}
