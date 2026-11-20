using DMFitness.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace DMFitness.Web.Common.Errors;

/// <summary>
///		Logs every unhandled exception and answers with a ProblemDetails body that carries a status and a generic title only.
///		A <see cref="DomainException"/> maps to 400 and every other exception to 500.
/// </summary>
/// <param name="problemDetailsService">
///		The service that writes the ProblemDetails body, adding the trace identifier.
/// </param>
/// <param name="logger">
///		The logger the exception is written to.
/// </param>
internal sealed class GlobalExceptionHandler(
	IProblemDetailsService problemDetailsService,
	ILogger<GlobalExceptionHandler> logger)
		: IExceptionHandler
{
	/// <summary>
	///		Logs the exception and writes the ProblemDetails response.
	/// </summary>
	/// <param name="httpContext">
	///		The context of the request that failed.
	/// </param>
	/// <param name="exception">
	///		The unhandled exception.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public async ValueTask<bool> TryHandleAsync(
		HttpContext httpContext,
		Exception exception,
		CancellationToken cancellationToken)
	{
		logger.LogError(
			exception,
			"Unhandled exception for {Method} {Path}, trace {TraceIdentifier}.",
			httpContext.Request.Method,
			httpContext.Request.Path,
			httpContext.TraceIdentifier);

		var statusCode = exception is DomainException
			? StatusCodes.Status400BadRequest
			: StatusCodes.Status500InternalServerError;

		httpContext.Response.StatusCode = statusCode;

		return await problemDetailsService.TryWriteAsync(
			new ProblemDetailsContext
			{
				HttpContext = httpContext,
				Exception = null,
				ProblemDetails = new ProblemDetails
				{
					Status = statusCode,
					Title = statusCode == StatusCodes.Status400BadRequest
						? "The request violates a business rule."
						: "An unexpected error occurred."
				}
			});
	}
}
