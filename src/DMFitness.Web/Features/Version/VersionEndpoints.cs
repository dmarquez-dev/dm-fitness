using System.Reflection;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DMFitness.Web.Features.Version;

/// <summary>
///		Maps the build version endpoint.
/// </summary>
public static class VersionEndpoints
{
	private static readonly BuildVersion _buildVersion = new(
		typeof(VersionEndpoints).Assembly
			.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
			?.InformationalVersion
				?? throw new InvalidOperationException("The DMFitness.Web assembly carries no informational version."));

	/// <summary>
	///		Maps GET /api/version, which returns the version of the running API.
	///		It is anonymous, exempt from the default-deny fallback policy.
	/// </summary>
	/// <param name="app">
	///		The route builder to map the endpoint on.
	/// </param>
	/// <returns>
	///		The route builder, for chaining.
	/// </returns>
	public static IEndpointRouteBuilder MapVersionEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app
			.MapGroup("/api/version")
			.WithTags("Version");

		group
			.MapGet(
				string.Empty,
				GetVersion)
			.WithName("getVersion")
			.WithSummary("The version of the running API. Anonymous.")
			.AllowAnonymous();

		return app;
	}

	/// <summary>
	///		Returns the informational version the DMFitness.Web assembly was built with, unchanged.
	/// </summary>
	private static Ok<BuildVersion> GetVersion() =>
		TypedResults.Ok(_buildVersion);
}
