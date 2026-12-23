using System.Text.Json;
using DMFitness.Application.Common.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DMFitness.Web.Common.Errors;

/// <summary>
///		Maps the errors of a failed result to the ProblemDetails response of its first error's type.
/// </summary>
public static class ErrorProblemMapping
{
	/// <summary>
	///		Maps the errors of a failed result to a ProblemDetails response chosen by the first error's type: Validation 400, NotFound 404, Conflict 409, Unauthorized 401, Forbidden 403 and Failure 500.
	///		Validation is a ValidationProblem holding every validation error, keyed by the camelCase top-level property name with any element index or nested path removed, so "Instructions[2]" is reported under "instructions".
	///		Every other type is a ProblemDetails whose detail is the first error's description.
	/// </summary>
	/// <typeparam name="TSuccess">
	///		The success result of the endpoint's typed result union.
	/// </typeparam>
	/// <param name="errors">
	///		The errors of the failed result, at least one.
	/// </param>
	/// <returns>
	///		The ProblemDetails response, as the endpoint's typed result union.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	///		Thrown when <paramref name="errors"/> is null.
	/// </exception>
	/// <exception cref="ArgumentOutOfRangeException">
	///		Thrown when <paramref name="errors"/> is empty.
	/// </exception>
	public static Results<TSuccess, ValidationProblem, ProblemHttpResult> ToProblem<TSuccess>(this IReadOnlyList<Error> errors)
		where TSuccess : IResult
	{
		ArgumentNullException.ThrowIfNull(errors);
		ArgumentOutOfRangeException.ThrowIfZero(errors.Count);

		var first = errors[0];

		if (first.Type == ErrorType.Validation)
		{
			var validationErrors = errors
				.Where(error =>
					error.Type == ErrorType.Validation)
				.GroupBy(error =>
					ToFieldKey(error.Code))
				.ToDictionary(
					group =>
						group.Key,
					group =>
						group
							.Select(error =>
								error.Description)
							.ToArray());

			return TypedResults.ValidationProblem(validationErrors);
		}

		var statusCode = first.Type switch
		{
			ErrorType.NotFound => StatusCodes.Status404NotFound,
			ErrorType.Conflict => StatusCodes.Status409Conflict,
			ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
			ErrorType.Forbidden => StatusCodes.Status403Forbidden,
			_ => StatusCodes.Status500InternalServerError
		};

		return TypedResults.Problem(
			detail: first.Description,
			statusCode: statusCode);
	}

	/// <summary>
	///		Turns a validation error's code, the failing property's path, into the errors key of its top-level property.
	/// </summary>
	/// <param name="code">
	///		The property path, for example "Name", "Instructions[2]" or "Address.Street".
	/// </param>
	/// <returns>
	///		The camelCase name of the top-level property, for example "name" or "instructions".
	/// </returns>
	private static string ToFieldKey(string code)
	{
		var end = code.IndexOfAny(['[', '.']);

		var topLevel = end < 0
			? code
			: code[..end];

		return JsonNamingPolicy.CamelCase.ConvertName(topLevel);
	}
}
