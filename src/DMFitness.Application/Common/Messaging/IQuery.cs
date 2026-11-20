namespace DMFitness.Application.Common.Messaging;

/// <summary>
///		Marks a read-only request whose handler returns its DTO directly.
/// </summary>
/// <typeparam name="TResult">
///		The type of the DTO the query returns.
/// </typeparam>
public interface IQuery<TResult>;
