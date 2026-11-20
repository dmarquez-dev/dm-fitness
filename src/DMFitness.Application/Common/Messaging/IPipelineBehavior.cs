namespace DMFitness.Application.Common.Messaging;

/// <summary>
///		Wraps the handling of a request with behavior that runs before or after the rest of the pipeline.
/// </summary>
/// <typeparam name="TRequest">
///		The type of the request.
/// </typeparam>
/// <typeparam name="TResponse">
///		The type of the response the pipeline returns.
/// </typeparam>
public interface IPipelineBehavior<TRequest, TResponse>
{
	/// <summary>
	///		Handles the request, invoking <paramref name="next"/> to run the rest of the pipeline.
	/// </summary>
	/// <param name="request">
	///		The request being handled.
	/// </param>
	/// <param name="next">
	///		Delegate that invokes the rest of the pipeline and, at its end, the handler.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task<TResponse> HandleAsync(
		TRequest request,
		Func<Task<TResponse>> next,
		CancellationToken cancellationToken);
}
