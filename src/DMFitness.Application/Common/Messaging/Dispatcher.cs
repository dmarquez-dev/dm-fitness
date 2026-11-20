using System.Collections.Concurrent;
using DMFitness.Application.Common.Results;

namespace DMFitness.Application.Common.Messaging;

/// <summary>
///		Dispatches commands and queries to their handlers through every registered pipeline behavior.
///		It builds one strongly typed wrapper per request type, once, and caches it.
/// </summary>
/// <param name="serviceProvider">
///		The provider from which handlers and pipeline behaviors are resolved.
/// </param>
public sealed class Dispatcher(
	IServiceProvider serviceProvider)
		: IDispatcher
{
	private static readonly ConcurrentDictionary<Type, object> _wrappers = new();

	/// <inheritdoc />
	public Task<Result<TResult>> SendAsync<TResult>(
		ICommand<TResult> command,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(command);

		var wrapper = (CommandHandlerWrapperBase<TResult>)_wrappers.GetOrAdd(
			command.GetType(),
			static commandType =>
				Activator.CreateInstance(
					typeof(CommandHandlerWrapper<,>)
						.MakeGenericType(
							commandType,
							typeof(TResult)))!);

		return wrapper.HandleAsync(
			command,
			serviceProvider,
			cancellationToken);
	}

	/// <inheritdoc />
	public Task<TResult> QueryAsync<TResult>(
		IQuery<TResult> query,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(query);

		var wrapper = (QueryHandlerWrapperBase<TResult>)_wrappers.GetOrAdd(
			query.GetType(),
			static queryType =>
				Activator.CreateInstance(
					typeof(QueryHandlerWrapper<,>)
						.MakeGenericType(
							queryType,
							typeof(TResult)))!);

		return wrapper.HandleAsync(
			query,
			serviceProvider,
			cancellationToken);
	}
}
