namespace DMFitness.Application.Features.Health.DTOs;

/// <summary>
///		The status of a health check or of the application as a whole.
/// </summary>
public enum HealthState
{
	/// <summary>
	///		The component is working normally.
	/// </summary>
	Healthy,

	/// <summary>
	///		The component is working with reduced capability.
	/// </summary>
	Degraded,

	/// <summary>
	///		The component is not working.
	/// </summary>
	Unhealthy
}
