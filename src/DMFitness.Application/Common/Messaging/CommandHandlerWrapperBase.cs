using DMFitness.Application.Common.Results;

namespace DMFitness.Application.Common.Messaging;

/// <summary>
///		Non-generic-over-the-command base that lets the dispatcher invoke a cached command wrapper.
/// </summary>
/// <typeparam name="TResult">
///		The type of the value returned on success.
/// </typeparam>
internal abstract class CommandHandlerWrapperBase<TResult>
{
	/// <summary>
	///		Runs the command through its pipeline behaviors and handler.
	/// </summary>
	/// <param name="command">
	///		The command to handle.
	/// </param>
	/// <param name="serviceProvider">
	///		The provider from which the handler and behaviors are resolved.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public abstract Task<Result<TResult>> HandleAsync(
		ICommand<TResult> command,
		IServiceProvider serviceProvider,
		CancellationToken cancellationToken);
}
