using DMFitness.Application.Common.Results;

namespace DMFitness.Application.Common.Messaging;

/// <summary>
///		Handles a command of type <typeparamref name="TCommand"/>.
/// </summary>
/// <typeparam name="TCommand">
///		The type of the command handled.
/// </typeparam>
/// <typeparam name="TResult">
///		The type of the value returned on success.
/// </typeparam>
public interface ICommandHandler<TCommand, TResult>
	where TCommand : ICommand<TResult>
{
	/// <summary>
	///		Handles the command and returns its outcome.
	/// </summary>
	/// <param name="command">
	///		The command to handle.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task<Result<TResult>> HandleAsync(
		TCommand command,
		CancellationToken cancellationToken);
}
