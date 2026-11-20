using DMFitness.Application.Common.Results;

namespace DMFitness.Application.Common.Messaging;

/// <summary>
///		Dispatches commands and queries to their handlers through the registered pipeline behaviors.
/// </summary>
public interface IDispatcher
{
	/// <summary>
	///		Dispatches a command to its handler and returns the command's outcome.
	/// </summary>
	/// <typeparam name="TResult">
	///		The type of the value returned on success.
	/// </typeparam>
	/// <param name="command">
	///		The command to dispatch.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <exception cref="ArgumentNullException">
	///		Thrown when <paramref name="command"/> is null.
	/// </exception>
	/// <exception cref="InvalidOperationException">
	///		Thrown when no handler is registered for the command's type.
	/// </exception>
	Task<Result<TResult>> SendAsync<TResult>(
		ICommand<TResult> command,
		CancellationToken cancellationToken);

	/// <summary>
	///		Dispatches a query to its handler and returns the query's DTO.
	/// </summary>
	/// <typeparam name="TResult">
	///		The type of the DTO the query returns.
	/// </typeparam>
	/// <param name="query">
	///		The query to dispatch.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <exception cref="ArgumentNullException">
	///		Thrown when <paramref name="query"/> is null.
	/// </exception>
	/// <exception cref="InvalidOperationException">
	///		Thrown when no handler is registered for the query's type.
	/// </exception>
	Task<TResult> QueryAsync<TResult>(
		IQuery<TResult> query,
		CancellationToken cancellationToken);
}
