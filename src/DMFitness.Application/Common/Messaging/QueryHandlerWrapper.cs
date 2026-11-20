using Microsoft.Extensions.DependencyInjection;

namespace DMFitness.Application.Common.Messaging;

/// <summary>
///		Strongly typed wrapper that composes every registered pipeline behavior around the handler of <typeparamref name="TQuery"/>.
/// </summary>
/// <typeparam name="TQuery">
///		The type of the query handled.
/// </typeparam>
/// <typeparam name="TResult">
///		The type of the DTO the query returns.
/// </typeparam>
internal sealed class QueryHandlerWrapper<TQuery, TResult>
	: QueryHandlerWrapperBase<TResult>
		where TQuery : IQuery<TResult>
{
	/// <inheritdoc />
	public override Task<TResult> HandleAsync(
		IQuery<TResult> query,
		IServiceProvider serviceProvider,
		CancellationToken cancellationToken)
	{
		var typedQuery = (TQuery)query;

		var handler = serviceProvider.GetService<IQueryHandler<TQuery, TResult>>()
			?? throw new InvalidOperationException($"No handler is registered for query '{typeof(TQuery).FullName}'.");

		var behaviors = serviceProvider
			.GetServices<IPipelineBehavior<TQuery, TResult>>()
			.Reverse()
			.ToList();

		Func<Task<TResult>> pipeline = () =>
			handler.HandleAsync(
				typedQuery,
				cancellationToken);

		foreach (var behavior in behaviors)
		{
			var next = pipeline;
			pipeline = () =>
				behavior.HandleAsync(
					typedQuery,
					next,
					cancellationToken);
		}

		return pipeline();
	}
}
