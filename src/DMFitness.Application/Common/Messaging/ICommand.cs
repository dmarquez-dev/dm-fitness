namespace DMFitness.Application.Common.Messaging;

/// <summary>
///		Marks a request that changes state and whose handler returns a <see cref="Results.Result{T}"/>.
/// </summary>
/// <typeparam name="TResult">
///		The type of the value returned on success.
/// </typeparam>
public interface ICommand<TResult>;
