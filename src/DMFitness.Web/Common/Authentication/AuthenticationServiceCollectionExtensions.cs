using DMAuth.AspNetCore;
using DMFitness.Application.Common.Interfaces;
using DMFitness.Web.Common.Configuration;
using Microsoft.AspNetCore.Authorization;

namespace DMFitness.Web.Common.Authentication;

/// <summary>
///		Registers the API's sign-in through DM Auth with the DMAuth.AspNetCore package, the default-deny authorization policy and the current user.
/// </summary>
public static class AuthenticationServiceCollectionExtensions
{
	/// <summary>
	///		The name of the session cookie.
	/// </summary>
	public const string SessionCookieName = "DMFitness.Session";

	// The section's keys Authority, ClientId and ClientSecret are required; the package validates them.
	private const string DmAuthSectionKey = "Authentication:DmAuth";

	/// <summary>
	///		Registers DM Auth sign-in, session refresh and sign-out through the DMAuth.AspNetCore package, as an API that answers 401 instead of redirecting.
	///		The settings are read from the "Authentication:DmAuth" section, and the package fails startup at this call when one of them is missing or invalid.
	///		The session cookie is named <see cref="SessionCookieName"/> under the default cookie scheme, and it, the correlation and the nonce cookies are always Secure outside Development.
	///		The client origins are the origins other than the API's own that the package's sign-in endpoint may return to, and the package fails startup at this call when one of them is not a bare origin, for example when it ends in a slash.
	///		A failed sign-in callback is redirected to the root of the first client origin, or to / of the API's origin when there is none.
	///		Every endpoint requires a signed-in user unless it is marked anonymous.
	/// </summary>
	/// <param name="services">
	///		The service collection to register into.
	/// </param>
	/// <param name="configuration">
	///		The application configuration, which holds the "Authentication:DmAuth" section.
	/// </param>
	/// <param name="environment">
	///		The host environment, which decides whether the cookies are always Secure.
	/// </param>
	/// <param name="clientOrigins">
	///		The configured client origins, which a sign-in may return to and whose first entry is where a failed sign-in lands.
	/// </param>
	/// <returns>
	///		The service collection, for chaining.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	///		Thrown when any argument is null.
	/// </exception>
	/// <exception cref="InvalidOperationException">
	///		Thrown by the package when a DM Auth setting is missing or invalid; the message names the setting.
	/// </exception>
	public static IServiceCollection AddDmAuthAuthentication(
		this IServiceCollection services,
		IConfiguration configuration,
		IHostEnvironment environment,
		ClientOrigins clientOrigins)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);
		ArgumentNullException.ThrowIfNull(environment);
		ArgumentNullException.ThrowIfNull(clientOrigins);

		services.AddDmAuth(options =>
		{
			configuration
				.GetSection(DmAuthSectionKey)
				.Bind(options);

			options.ApiMode = true;
			options.SessionCookieName = SessionCookieName;
			options.RequireSecureCookies = !environment.IsDevelopment();
			options.AllowedReturnOrigins = [.. clientOrigins.Values];
			options.SignInFailureRedirectUri = clientOrigins.Values.Count == 0
				? "/"
				: clientOrigins.Values[0].TrimEnd('/') + "/";
		});

		services
			.AddAuthorizationBuilder()
			.SetFallbackPolicy(
				new AuthorizationPolicyBuilder()
					.RequireAuthenticatedUser()
					.Build());

		services.AddHttpContextAccessor();
		services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

		return services;
	}
}
