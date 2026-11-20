namespace DMFitness.Application.Features.Health.DTOs;

/// <summary>
///		Selects which health checks are run.
/// </summary>
public enum HealthScope
{
	/// <summary>
	///		Checks that need no external dependency.
	/// </summary>
	Live,

	/// <summary>
	///		The live checks plus checks of external dependencies such as the database.
	/// </summary>
	Ready
}
