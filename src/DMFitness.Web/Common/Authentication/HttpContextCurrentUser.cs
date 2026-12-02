using DMFitness.Application.Common.Interfaces;

namespace DMFitness.Web.Common.Authentication;

/// <summary>
///		Reads the signed-in user from the current request's principal, whose claims come from DM Auth's ID token unmapped.
///		Every member returns null outside an HTTP request or when the request has no signed-in user.
/// </summary>
/// <param name="httpContextAccessor">
///		The accessor of the current request.
/// </param>
public sealed class HttpContextCurrentUser(
	IHttpContextAccessor httpContextAccessor)
		: ICurrentUser
{
	/// <summary>
	///		Gets the "sub" claim of the signed-in user, or null when there is none.
	/// </summary>
	public string? Subject =>
		FindClaim("sub");

	/// <summary>
	///		Gets the "name" claim of the signed-in user, or null when it is absent.
	/// </summary>
	public string? Name =>
		FindClaim("name");

	/// <summary>
	///		Gets the "email" claim of the signed-in user, or null when it is absent.
	/// </summary>
	public string? Email =>
		FindClaim("email");

	/// <summary>
	///		Finds a claim of the signed-in user.
	/// </summary>
	/// <param name="type">
	///		The claim type.
	/// </param>
	/// <returns>
	///		The claim's value, or null when the request has no signed-in user or the claim is absent.
	/// </returns>
	private string? FindClaim(string type)
	{
		var user = httpContextAccessor.HttpContext?.User;

		if (user?.Identity?.IsAuthenticated != true)
		{
			return null;
		}

		return user.FindFirst(type)?.Value;
	}
}
