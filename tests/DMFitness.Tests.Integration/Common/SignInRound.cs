namespace DMFitness.Tests.Integration.Common;

/// <summary>
///		The two responses of a sign-in round trip.
/// </summary>
/// <param name="Challenge">
///		The 302 from GET /api/auth/login to DM Auth's authorization endpoint.
/// </param>
/// <param name="Callback">
///		The response of the /signin-oidc callback, which sets the session cookie.
/// </param>
public sealed record SignInRound(
	HttpResponseMessage Challenge,
	HttpResponseMessage Callback)
		: IDisposable
{
	/// <summary>
	///		Disposes both responses.
	/// </summary>
	public void Dispose()
	{
		Challenge.Dispose();
		Callback.Dispose();
	}
}
