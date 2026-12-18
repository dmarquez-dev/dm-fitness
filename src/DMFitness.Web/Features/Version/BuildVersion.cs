namespace DMFitness.Web.Features.Version;

/// <summary>
///		The response body of GET /api/version.
/// </summary>
/// <param name="Version">
///		The informational version the running API was built with, for example "0.1.57+62cb5a5", or "0.1.0-dev" on a build given no version.
/// </param>
public sealed record BuildVersion(
	string Version);
