// frozen: 20261120-0335-foundation, Gate 2
//
// Application-layer surface shared by T1 (declares and implements), T2 (implements IHealthCheckRunner)
// and T3 (registers, dispatches, and substitutes IHealthCheckRunner in integration tests).
// Declarations only.
//
// Source-tree homes. Every type below is declared exactly once, in the T1-owned file named in its
// comment; T2 and T3 import those files' namespaces and never re-declare any of them.
// T1-internal types (Result<T>, Error, ErrorType, ICommand<T>, ICommandHandler<,>, IQueryHandler<,>,
// IPipelineBehavior<,>, the validation behavior, the handler) are not part of this contract: no other
// task calls them this session.
//
// Dispatcher: hand-rolled, with no mediator package (user's Gate 2 answer: no dependency whose licence
// could change later), shaped per dotnet-format.md section 10 Dispatcher (amended A1, E2 B4/B5).
//   - Dispatch entry point Web uses: IDispatcher.QueryAsync, declared below and resolved from DI after
//     AddApplication. IDispatcher also carries T1's command-dispatch member SendAsync, returning
//     Task<Result<TResult>>, which is T1-internal this session because no other task sends a command.
//   - The dispatcher caches one strongly typed wrapper per request type and uses no `dynamic`. Every
//     registered IPipelineBehavior<TRequest, TResponse> for the request runs around its handler.
//   - IQuery<TResult> derives nothing. The validation behavior is a command behavior only
//     (IPipelineBehavior<TCommand, Result<TResult>>, TCommand : ICommand<TResult>); queries have no
//     validators and never pass through it.
//
// Error cases:
//   - AddApplication: null services -> ArgumentNullException.
//   - IDispatcher.QueryAsync: null query -> ArgumentNullException; no handler registered for the
//     query's type -> InvalidOperationException naming that type.
//   - Dispatching GetHealthQuery: never returns null. An exception thrown by IHealthCheckRunner
//     propagates unchanged to the caller (it is a defect; Web's global handler turns it into a 500
//     ProblemDetails, per health-api.openapi.yaml). Queries have no validators and do not pass
//     through the validation behavior.
//   - IHealthCheckRunner.RunAsync: honours cancellationToken (OperationCanceledException); never
//     returns null; returns an empty list when the scope has no checks.
//
// Ordering guarantees:
//   - GetHealthQuery's HealthDto.Status is the worst status among HealthDto.Checks
//     (Unhealthy > Degraded > Healthy), and Healthy when Checks is empty.
//   - HealthDto.Checks preserves the order IHealthCheckRunner returned.
//   - The handler passes GetHealthQuery.Scope and the caller's CancellationToken to RunAsync unchanged.

using Microsoft.Extensions.DependencyInjection;

namespace DMFitness.Application.Common.Messaging
{
	// src/DMFitness.Application/Common/Messaging/IQuery.cs
	public interface IQuery<TResult>;

	// src/DMFitness.Application/Common/Messaging/IDispatcher.cs
	// Registered by AddApplication. Only the member below is consumed outside T1 this session.
	public interface IDispatcher
	{
		Task<TResult> QueryAsync<TResult>(
			IQuery<TResult> query,
			CancellationToken cancellationToken);
	}
}

namespace DMFitness.Application.Features.Health.DTOs
{
	// src/DMFitness.Application/Features/Health/DTOs/HealthScope.cs
	// Live: checks that need no external dependency (serves GET /health).
	// Ready: Live checks plus external dependencies such as the database (serves GET /health/ready).
	public enum HealthScope
	{
		Live,
		Ready
	}

	// src/DMFitness.Application/Features/Health/DTOs/HealthState.cs
	// Serialized over HTTP as its member name ("Healthy", "Degraded", "Unhealthy").
	public enum HealthState
	{
		Healthy,
		Degraded,
		Unhealthy
	}

	// src/DMFitness.Application/Features/Health/DTOs/HealthCheckDto.cs
	// Name is non-null and non-empty.
	public record HealthCheckDto(
		string Name,
		HealthState Status);
}

namespace DMFitness.Application.Features.Health.Queries.GetHealth
{
	using DMFitness.Application.Common.Messaging;
	using DMFitness.Application.Features.Health.DTOs;

	// src/DMFitness.Application/Features/Health/Queries/GetHealth/HealthDto.cs
	// Checks is non-null, possibly empty.
	public record HealthDto(
		HealthState Status,
		IReadOnlyList<HealthCheckDto> Checks);

	// src/DMFitness.Application/Features/Health/Queries/GetHealth/GetHealthQuery.cs
	public record GetHealthQuery(
		HealthScope Scope)
			: IQuery<HealthDto>;
}

namespace DMFitness.Application.Common.Interfaces
{
	using DMFitness.Application.Features.Health.DTOs;

	// src/DMFitness.Application/Common/Interfaces/IHealthCheckRunner.cs
	// Declared by T1, implemented by T2 (Infrastructure), called by T1's GetHealthQuery handler,
	// substituted by T3's integration tests.
	public interface IHealthCheckRunner
	{
		Task<IReadOnlyList<HealthCheckDto>> RunAsync(
			HealthScope scope,
			CancellationToken cancellationToken);
	}
}

namespace DMFitness.Application
{
	// src/DMFitness.Application/DependencyInjection.cs
	// Registers IDispatcher, every handler and validator in the Application assembly, and one closed
	// validation pipeline behavior per command. Does not register IHealthCheckRunner (AddInfrastructure
	// does).
	public static class DependencyInjection
	{
		public static extern IServiceCollection AddApplication(this IServiceCollection services);
	}
}
