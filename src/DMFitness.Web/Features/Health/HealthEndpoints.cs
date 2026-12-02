using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Health.DTOs;
using DMFitness.Application.Features.Health.Queries.GetHealth;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DMFitness.Web.Features.Health;

/// <summary>
///		Maps the liveness and readiness endpoints.
/// </summary>
public static class HealthEndpoints
{
	/// <summary>
	///		Maps GET /health, which runs the live checks, and GET /health/ready, which runs the live and ready checks.
	///		Both return 200 when the status is Healthy or Degraded and 503 when it is Unhealthy, with the same body.
	///		Both are anonymous, exempt from the default-deny fallback policy.
	/// </summary>
	/// <param name="app">
	///		The route builder to map the endpoints on.
	/// </param>
	/// <returns>
	///		The route builder, for chaining.
	/// </returns>
	public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app
			.MapGroup("/health")
			.WithTags("Health")
			.AllowAnonymous();

		group
			.MapGet(
				string.Empty,
				GetHealthAsync)
			.WithName("getHealth")
			.WithSummary("Liveness. Runs HealthScope.Live checks only; never touches the database.")
			.Produces<HealthDto>(StatusCodes.Status503ServiceUnavailable)
			.ProducesProblem(StatusCodes.Status500InternalServerError);

		group
			.MapGet(
				"/ready",
				GetReadinessAsync)
			.WithName("getReadiness")
			.WithSummary("Readiness. Runs HealthScope.Ready checks; checks always contains the database entry.")
			.Produces<HealthDto>(StatusCodes.Status503ServiceUnavailable)
			.ProducesProblem(StatusCodes.Status500InternalServerError);

		return app;
	}

	/// <summary>
	///		Dispatches the live-scope health query and maps its status to the response code.
	/// </summary>
	/// <param name="dispatcher">
	///		The dispatcher that runs the query.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	private static async Task<Results<Ok<HealthDto>, JsonHttpResult<HealthDto>>> GetHealthAsync(
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var health = await dispatcher.QueryAsync(
			new GetHealthQuery(HealthScope.Live),
			cancellationToken);

		return ToResponse(health);
	}

	/// <summary>
	///		Dispatches the ready-scope health query and maps its status to the response code.
	/// </summary>
	/// <param name="dispatcher">
	///		The dispatcher that runs the query.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	private static async Task<Results<Ok<HealthDto>, JsonHttpResult<HealthDto>>> GetReadinessAsync(
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var health = await dispatcher.QueryAsync(
			new GetHealthQuery(HealthScope.Ready),
			cancellationToken);

		return ToResponse(health);
	}

	/// <summary>
	///		Maps a health result to 200 when its status is Healthy or Degraded and to 503 when it is Unhealthy.
	/// </summary>
	/// <param name="health">
	///		The health result the query returned.
	/// </param>
	private static Results<Ok<HealthDto>, JsonHttpResult<HealthDto>> ToResponse(HealthDto health)
	{
		if (health.Status == HealthState.Unhealthy)
		{
			return TypedResults.Json(
				health,
				statusCode: StatusCodes.Status503ServiceUnavailable);
		}

		return TypedResults.Ok(health);
	}
}
