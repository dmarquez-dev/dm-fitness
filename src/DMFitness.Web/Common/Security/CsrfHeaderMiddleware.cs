using Microsoft.AspNetCore.Mvc;

namespace DMFitness.Web.Common.Security;

/// <summary>
///		Requires the anti-forgery header "X-CSRF: 1" on every POST, PUT, PATCH and DELETE request.
///		It runs before authentication, authorization and every handler, so a request without the header is answered with 400 ProblemDetails, signed in or not.
///		A browser cannot send the custom header cross-origin without a CORS preflight, which only the configured origins pass.
/// </summary>
/// <param name="next">
///		The rest of the pipeline.
/// </param>
/// <param name="problemDetailsService">
///		The service that writes the ProblemDetails body.
/// </param>
public sealed class CsrfHeaderMiddleware(
	RequestDelegate next,
	IProblemDetailsService problemDetailsService)
{
	/// <summary>
	///		The name of the anti-forgery header.
	/// </summary>
	public const string HeaderName = "X-CSRF";

	/// <summary>
	///		The only value the anti-forgery header may carry.
	/// </summary>
	public const string HeaderValue = "1";

	/// <summary>
	///		Rejects a state-changing request that lacks the header, and passes every other request on.
	/// </summary>
	/// <param name="context">
	///		The context of the current request.
	/// </param>
	public async Task InvokeAsync(HttpContext context)
	{
		var method = context.Request.Method;

		var stateChanging = HttpMethods.IsPost(method)
			|| HttpMethods.IsPut(method)
			|| HttpMethods.IsPatch(method)
			|| HttpMethods.IsDelete(method);

		if (!stateChanging
			|| context.Request.Headers[HeaderName] == HeaderValue)
		{
			await next(context);

			return;
		}

		context.Response.StatusCode = StatusCodes.Status400BadRequest;

		await problemDetailsService.WriteAsync(
			new ProblemDetailsContext
			{
				HttpContext = context,
				ProblemDetails = new ProblemDetails
				{
					Status = StatusCodes.Status400BadRequest,
					Title = "The X-CSRF header is missing or invalid.",
					Detail = "A POST, PUT, PATCH or DELETE request must carry the header X-CSRF with the value 1."
				}
			});
	}
}
