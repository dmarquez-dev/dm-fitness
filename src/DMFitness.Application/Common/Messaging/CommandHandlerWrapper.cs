using DMFitness.Application.Common.Results;
using Microsoft.Extensions.DependencyInjection;

namespace DMFitness.Application.Common.Messaging;

/// <summary>
///		Strongly typed wrapper that composes every registered pipeline behavior around the handler of <typeparamref name="TCommand"/>.
/// </summary>
/// <typeparam name="TCommand">
///		The type of the command handled.
/// </typeparam>
/// <typeparam name="TResult">
///		The type of the value returned on success.
/// </typeparam>
internal sealed class CommandHandlerWrapper<TCommand, TResult>
	: CommandHandlerWrapperBase<TResult>
		where TCommand : ICommand<TResult>
{
	/// <inheritdoc />
	public override Task<Result<TResult>> HandleAsync(
		ICommand<TResult> command,
		IServiceProvider serviceProvider,
		CancellationToken cancellationToken)
	{
		var typedCommand = (TCommand)command;

		var handler = serviceProvider.GetService<ICommandHandler<TCommand, TResult>>()
			?? throw new InvalidOperationException($"No handler is registered for command '{typeof(TCommand).FullName}'.");

		var behaviors = serviceProvider
			.GetServices<IPipelineBehavior<TCommand, Result<TResult>>>()
			.Reverse()
			.ToList();

		Func<Task<Result<TResult>>> pipeline = () =>
			handler.HandleAsync(
				typedCommand,
				cancellationToken);

		foreach (var behavior in behaviors)
		{
			var next = pipeline;
			pipeline = () =>
				behavior.HandleAsync(
					typedCommand,
					next,
					cancellationToken);
		}

		return pipeline();
	}
}
