namespace DMFitness.Application.Common.Messaging;

/// <summary>
///		Non-generic-over-the-query base that lets the dispatcher invoke a cached query wrapper.
/// </summary>
/// <typeparam name="TResult">
///		The type of the DTO the query returns.
/// </typeparam>
internal abstract class QueryHandlerWrapperBase<TResult>
{
	/// <summary>
	///		Runs the query through its pipeline behaviors and handler.
	/// </summary>
	/// <param name="query">
	///		The query to handle.
	/// </param>
	/// <param name="serviceProvider">
	///		The provider from which the handler and behaviors are resolved.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public abstract Task<TResult> HandleAsync(
		IQuery<TResult> query,
		IServiceProvider serviceProvider,
		CancellationToken cancellationToken);
}
