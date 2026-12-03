using System.Globalization;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Exercises.DTOs;
using DMFitness.Application.Features.Exercises.Queries.GetExercise;
using DMFitness.Application.Features.Exercises.Queries.ListExercises;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DMFitness.Web.Features.Exercises;

/// <summary>
///		Maps the exercise catalog endpoints.
/// </summary>
public static class ExerciseEndpoints
{
	private const int DefaultPage = 1;

	private const int MinPage = 1;

	private const int MaxPage = 10000;

	private const int DefaultPageSize = 20;

	private const int MinPageSize = 1;

	private const int MaxPageSize = 100;

	private const int MaxSearchLength = 100;

	/// <summary>
	///		Maps GET /api/exercises and GET /api/exercises/{id}, which the default-deny fallback policy protects.
	/// </summary>
	/// <param name="app">
	///		The route builder to map the endpoints on.
	/// </param>
	/// <returns>
	///		The route builder, for chaining.
	/// </returns>
	public static IEndpointRouteBuilder MapExerciseEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app
			.MapGroup("/api/exercises")
			.WithTags("Exercises");

		group
			.MapGet(
				string.Empty,
				ListExercisesAsync)
			.WithName("listExercises")
			.WithSummary("One page of the exercise catalog, filtered and ordered by name.")
			.ProducesProblem(StatusCodes.Status401Unauthorized);

		group
			.MapGet(
				"/{id}",
				GetExerciseAsync)
			.WithName("getExercise")
			.WithSummary("The full detail of one exercise.")
			.ProducesProblem(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status404NotFound);

		return app;
	}

	/// <summary>
	///		Validates the paging and search parameters, then dispatches <see cref="ListExercisesQuery"/> and returns the page.
	///		Every invalid parameter is reported in the errors of one 400 ValidationProblem, and the query is not dispatched.
	/// </summary>
	/// <param name="search">
	///		The text to search exercise names for; at most 100 characters after trimming.
	/// </param>
	/// <param name="muscle">
	///		The primary muscle to filter by.
	/// </param>
	/// <param name="equipment">
	///		The equipment to filter by.
	/// </param>
	/// <param name="level">
	///		The level to filter by.
	/// </param>
	/// <param name="category">
	///		The category to filter by.
	/// </param>
	/// <param name="page">
	///		The one-based page number, an integer from 1 to 10000; 1 when absent.
	///		It is bound as text so that a value that is not an integer is reported in the errors rather than refused by binding.
	/// </param>
	/// <param name="pageSize">
	///		The page size, an integer from 1 to 100; 20 when absent.
	///		It is bound as text so that a value that is not an integer is reported in the errors rather than refused by binding.
	/// </param>
	/// <param name="dispatcher">
	///		The dispatcher that runs the query.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	private static async Task<Results<Ok<ExercisePageDto>, ValidationProblem>> ListExercisesAsync(
		string? search,
		string? muscle,
		string? equipment,
		string? level,
		string? category,
		string? page,
		string? pageSize,
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var errors = new Dictionary<string, string[]>();

		var pageNumber = ParseInRange(
			page,
			nameof(page),
			DefaultPage,
			MinPage,
			MaxPage,
			errors);

		var pageSizeNumber = ParseInRange(
			pageSize,
			nameof(pageSize),
			DefaultPageSize,
			MinPageSize,
			MaxPageSize,
			errors);

		if (search is not null
			&& search.Trim().Length > MaxSearchLength)
		{
			errors[nameof(search)] = [$"search must be at most {MaxSearchLength} characters after trimming."];
		}

		if (errors.Count > 0)
		{
			return TypedResults.ValidationProblem(errors);
		}

		var query = new ListExercisesQuery(
			search,
			muscle,
			equipment,
			level,
			category,
			pageNumber,
			pageSizeNumber);

		var exercisePage = await dispatcher.QueryAsync(
			query,
			cancellationToken);

		return TypedResults.Ok(exercisePage);
	}

	/// <summary>
	///		Dispatches <see cref="GetExerciseQuery"/> and returns the exercise, or 404 ProblemDetails when the id is not a GUID or no exercise has it.
	///		A malformed id is answered without dispatching the query.
	/// </summary>
	/// <param name="id">
	///		The route segment holding the exercise's id.
	/// </param>
	/// <param name="dispatcher">
	///		The dispatcher that runs the query.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	private static async Task<Results<Ok<ExerciseDto>, ProblemHttpResult>> GetExerciseAsync(
		string id,
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		if (!Guid.TryParse(id, out var exerciseId))
		{
			return ExerciseNotFound();
		}

		var exercise = await dispatcher.QueryAsync(
			new GetExerciseQuery(exerciseId),
			cancellationToken);

		if (exercise is null)
		{
			return ExerciseNotFound();
		}

		return TypedResults.Ok(exercise);
	}

	/// <summary>
	///		Parses an optional integer query parameter and checks it against an inclusive range, recording an error under its name when it is not an integer or is out of range.
	/// </summary>
	/// <param name="value">
	///		The raw query value, or null when absent.
	/// </param>
	/// <param name="name">
	///		The parameter name, used as the errors key.
	/// </param>
	/// <param name="defaultValue">
	///		The value used when the parameter is absent.
	/// </param>
	/// <param name="min">
	///		The smallest allowed value.
	/// </param>
	/// <param name="max">
	///		The largest allowed value.
	/// </param>
	/// <param name="errors">
	///		The errors collected so far, keyed by parameter name.
	/// </param>
	/// <returns>
	///		The parsed value, or the default when the parameter is absent or invalid.
	/// </returns>
	private static int ParseInRange(
		string? value,
		string name,
		int defaultValue,
		int min,
		int max,
		Dictionary<string, string[]> errors)
	{
		if (value is null)
		{
			return defaultValue;
		}

		if (!int.TryParse(
			value,
			NumberStyles.Integer,
			CultureInfo.InvariantCulture,
			out var number))
		{
			errors[name] = [$"{name} must be an integer from {min} to {max}."];

			return defaultValue;
		}

		if (number < min
			|| number > max)
		{
			errors[name] = [$"{name} must be from {min} to {max}."];

			return defaultValue;
		}

		return number;
	}

	/// <summary>
	///		Builds the 404 ProblemDetails answered when no exercise has the requested id.
	/// </summary>
	/// <returns>
	///		The 404 result.
	/// </returns>
	private static ProblemHttpResult ExerciseNotFound() =>
		TypedResults.Problem(
			detail: "Exercise not found.",
			statusCode: StatusCodes.Status404NotFound);
}
