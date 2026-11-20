namespace DMFitness.Application.Common.Messaging;

/// <summary>
///		Handles a query of type <typeparamref name="TQuery"/>.
/// </summary>
/// <typeparam name="TQuery">
///		The type of the query handled.
/// </typeparam>
/// <typeparam name="TResult">
///		The type of the DTO the query returns.
/// </typeparam>
public interface IQueryHandler<TQuery, TResult>
	where TQuery : IQuery<TResult>
{
	/// <summary>
	///		Handles the query and returns its DTO.
	/// </summary>
	/// <param name="query">
	///		The query to handle.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task<TResult> HandleAsync(
		TQuery query,
		CancellationToken cancellationToken);
}
