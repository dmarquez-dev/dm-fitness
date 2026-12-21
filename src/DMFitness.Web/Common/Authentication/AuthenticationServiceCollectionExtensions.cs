using DMFitness.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace DMFitness.Web.Common.Authentication;

/// <summary>
///		Registers the API's sign-in through DM Auth: a cookie session, OpenID Connect as a confidential client, the default-deny authorization policy and the current user.
/// </summary>
public static class AuthenticationServiceCollectionExtensions
{
	/// <summary>
	///		The name of the session cookie.
	/// </summary>
	public const string SessionCookieName = "DMFitness.Session";

	private static readonly TimeSpan DmAuthTimeout = TimeSpan.FromSeconds(10);

	/// <summary>
	///		Registers cookie authentication as the default scheme and OpenID Connect against DM Auth as the sign-in scheme.
	///		The flow is Authorization Code with PKCE S256, query response mode and client_secret_post, and the tokens are saved in the encrypted session cookie.
	///		Every endpoint requires a signed-in user unless it is marked anonymous.
	///		The session, correlation and nonce cookies are always Secure outside Development; in Development they are Secure only over https, because the API is served over http there.
	/// </summary>
	/// <param name="services">
	///		The service collection to register into.
	/// </param>
	/// <param name="settings">
	///		The validated DM Auth settings.
	/// </param>
	/// <param name="environment">
	///		The host environment, which decides whether the cookies are always Secure.
	/// </param>
	/// <returns>
	///		The service collection, for chaining.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	///		Thrown when any argument is null.
	/// </exception>
	public static IServiceCollection AddDmAuthAuthentication(
		this IServiceCollection services,
		DmAuthSettings settings,
		IHostEnvironment environment)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(settings);
		ArgumentNullException.ThrowIfNull(environment);

		var cookieSecurePolicy = environment.IsDevelopment()
			? CookieSecurePolicy.SameAsRequest
			: CookieSecurePolicy.Always;

		services.AddHttpClient(
			DmAuthTokenClient.HttpClientName,
			client =>
			{
				client.Timeout = DmAuthTimeout;
			});

		services.AddSingleton<DmAuthTokenClient>();
		services.AddSingleton<SharedTokenRefresher>();
		services.AddSingleton<SessionCookieEvents>();
		services.AddSingleton<SignInEvents>();

		services
			.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
			.AddCookie(options =>
			{
				options.Cookie.Name = SessionCookieName;
				options.Cookie.HttpOnly = true;
				options.Cookie.SameSite = SameSiteMode.Lax;
				options.Cookie.SecurePolicy = cookieSecurePolicy;
				options.EventsType = typeof(SessionCookieEvents);
			})
			.AddOpenIdConnect(options =>
			{
				options.Authority = settings.Authority.OriginalString;
				options.ClientId = settings.ClientId;
				options.ClientSecret = settings.ClientSecret;
				options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
				options.ResponseType = OpenIdConnectResponseType.Code;
				options.ResponseMode = OpenIdConnectResponseMode.Query;
				options.UsePkce = true;
				options.SaveTokens = true;
				options.GetClaimsFromUserInfoEndpoint = false;
				options.MapInboundClaims = false;
				options.TokenValidationParameters.NameClaimType = "name";
				options.EventsType = typeof(SignInEvents);

				options.Scope.Clear();
				options.Scope.Add("openid");
				options.Scope.Add("profile");
				options.Scope.Add("email");
				options.Scope.Add("offline_access");

				options.CorrelationCookie.HttpOnly = true;
				options.CorrelationCookie.SameSite = SameSiteMode.Lax;
				options.CorrelationCookie.SecurePolicy = cookieSecurePolicy;
				options.NonceCookie.HttpOnly = true;
				options.NonceCookie.SameSite = SameSiteMode.Lax;
				options.NonceCookie.SecurePolicy = cookieSecurePolicy;
			});

		// The handler's code exchange and discovery go through the same named client as the refresh and revocation calls, so they share its timeout.
		services
			.AddOptions<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme)
			.Configure<IHttpClientFactory>((options, httpClientFactory) =>
				options.Backchannel = httpClientFactory.CreateClient(DmAuthTokenClient.HttpClientName));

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
