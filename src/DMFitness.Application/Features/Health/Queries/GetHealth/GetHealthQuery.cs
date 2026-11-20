using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Health.DTOs;

namespace DMFitness.Application.Features.Health.Queries.GetHealth;

/// <summary>
///		Requests the health of the application for one scope.
/// </summary>
/// <param name="Scope">
///		The scope whose checks are run.
/// </param>
public record GetHealthQuery(
	HealthScope Scope)
		: IQuery<HealthDto>;
