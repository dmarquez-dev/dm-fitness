using System.Globalization;
using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Exercises;
using DMFitness.Application.Features.Exercises.Commands.CreateExercise;
using DMFitness.Application.Features.Exercises.Commands.DeleteExercise;
using DMFitness.Application.Features.Exercises.Commands.UpdateExercise;
using DMFitness.Application.Features.Exercises.DTOs;
using DMFitness.Application.Features.Exercises.Queries.GetExercise;
using DMFitness.Application.Features.Exercises.Queries.ListExercises;
using DMFitness.Web.Common.Errors;
using DMFitness.Web.Features.Exercises.Requests;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DMFitness.Web.Features.Exercises;

/// <summary>
///		Maps the exercise endpoints: the list and detail of the catalog and the caller's own custom exercises, and the create, update and delete of custom exercises.
///		The owner is always the signed-in user's subject, never a value from the request.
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

	private const string CatalogSource = "catalog";

	private const string MineSource = "mine";

	/// <summary>
	///		Maps GET and POST /api/exercises and GET, PUT and DELETE /api/exercises/{id}, which the default-deny fallback policy protects.
	///		POST, PUT and DELETE also pass the app-wide X-Requested-With check first.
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
			.MapPost(
				string.Empty,
				CreateExerciseAsync)
			.WithName("createExercise")
			.WithSummary("Creates a custom exercise owned by the signed-in user.")
			.ProducesProblem(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status409Conflict);

		group
			.MapGet(
				"/{id}",
				GetExerciseAsync)
			.WithName("getExercise")
			.WithSummary("The full detail of one exercise.")
			.ProducesProblem(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status404NotFound);

		group
			.MapPut(
				"/{id}",
				UpdateExerciseAsync)
			.WithName("updateExercise")
			.WithSummary("Replaces every field of one of the signed-in user's custom exercises.")
			.ProducesProblem(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status404NotFound)
			.ProducesProblem(StatusCodes.Status409Conflict);

		group
			.MapDelete(
				"/{id}",
				DeleteExerciseAsync)
			.WithName("deleteExercise")
			.WithSummary("Deletes one of the signed-in user's custom exercises.")
			.ProducesProblem(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status404NotFound);

		return app;
	}

	/// <summary>
	///		Validates the paging, search and source parameters, then dispatches <see cref="ListExercisesQuery"/> for the signed-in user and returns the page.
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
	/// <param name="source">
	///		Absent for the catalog and the caller's own custom exercises, "catalog" for the catalog only, or "mine" for the caller's own only, matched exactly.
	///		Any other value, the empty string included, is reported in the errors.
	/// </param>
	/// <param name="page">
	///		The one-based page number, an integer from 1 to 10000; 1 when absent.
	///		It is bound as text so that a value that is not an integer is reported in the errors rather than refused by binding.
	/// </param>
	/// <param name="pageSize">
	///		The page size, an integer from 1 to 100; 20 when absent.
	///		It is bound as text so that a value that is not an integer is reported in the errors rather than refused by binding.
	/// </param>
	/// <param name="currentUser">
	///		The signed-in user, whose subject is the owner the list is read for.
	/// </param>
	/// <param name="dispatcher">
	///		The dispatcher that runs the query.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the request has no signed-in user's subject, which the fallback policy rules out.
	/// </exception>
	private static async Task<Results<Ok<ExercisePageDto>, ValidationProblem>> ListExercisesAsync(
		string? search,
		string? muscle,
		string? equipment,
		string? level,
		string? category,
		string? source,
		string? page,
		string? pageSize,
		ICurrentUser currentUser,
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var ownerSubject = RequireSubject(currentUser);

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

		var exerciseSource = ParseSource(
			source,
			errors);

		if (errors.Count > 0)
		{
			return TypedResults.ValidationProblem(errors);
		}

		var query = new ListExercisesQuery(
			ownerSubject,
			search,
			muscle,
			equipment,
			level,
			category,
			exerciseSource,
			pageNumber,
			pageSizeNumber);

		var exercisePage = await dispatcher.QueryAsync(
			query,
			cancellationToken);

		return TypedResults.Ok(exercisePage);
	}

	/// <summary>
	///		Dispatches <see cref="CreateExerciseCommand"/> for the signed-in user and answers 201 with the new exercise and its Location.
	///		A body that breaks a field rule answers 400 ValidationProblem, and a name the user already has answers 409 ProblemDetails.
	/// </summary>
	/// <param name="request">
	///		The body holding the exercise's fields.
	/// </param>
	/// <param name="currentUser">
	///		The signed-in user, who owns the new exercise.
	/// </param>
	/// <param name="dispatcher">
	///		The dispatcher that runs the command.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the request has no signed-in user's subject, which the fallback policy rules out.
	/// </exception>
	private static async Task<Results<Created<ExerciseDto>, ValidationProblem, ProblemHttpResult>> CreateExerciseAsync(
		ExerciseRequest request,
		ICurrentUser currentUser,
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var command = new CreateExerciseCommand(
			RequireSubject(currentUser),
			request.Name,
			request.Force,
			request.Level,
			request.Mechanic,
			request.Equipment,
			request.PrimaryMuscles,
			request.SecondaryMuscles,
			request.Instructions,
			request.Category);

		var result = await dispatcher.SendAsync(
			command,
			cancellationToken);

		if (!result.IsSuccess)
		{
			return result.Errors.ToProblem<Created<ExerciseDto>>();
		}

		var exercise = result.Value!;

		return TypedResults.Created(
			$"/api/exercises/{exercise.Id}",
			exercise);
	}

	/// <summary>
	///		Dispatches <see cref="GetExerciseQuery"/> for the signed-in user and returns the exercise, or 404 ProblemDetails when the id is not a GUID or the user can see no exercise with it.
	///		A malformed id is answered without dispatching the query.
	/// </summary>
	/// <param name="id">
	///		The route segment holding the exercise's id.
	/// </param>
	/// <param name="currentUser">
	///		The signed-in user, whose custom exercises the read may return.
	/// </param>
	/// <param name="dispatcher">
	///		The dispatcher that runs the query.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the request has no signed-in user's subject, which the fallback policy rules out.
	/// </exception>
	private static async Task<Results<Ok<ExerciseDto>, ProblemHttpResult>> GetExerciseAsync(
		string id,
		ICurrentUser currentUser,
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var ownerSubject = RequireSubject(currentUser);

		if (!Guid.TryParse(id, out var exerciseId))
		{
			return ExerciseNotFound();
		}

		var exercise = await dispatcher.QueryAsync(
			new GetExerciseQuery(
				exerciseId,
				ownerSubject),
			cancellationToken);

		if (exercise is null)
		{
			return ExerciseNotFound();
		}

		return TypedResults.Ok(exercise);
	}

	/// <summary>
	///		Dispatches <see cref="UpdateExerciseCommand"/> for the signed-in user and answers 200 with the updated exercise.
	///		A malformed id answers 404 without dispatching; then a body that breaks a field rule answers 400 ValidationProblem, an exercise the user does not own answers 404, and a name another of the user's exercises has answers 409.
	/// </summary>
	/// <param name="id">
	///		The route segment holding the exercise's id.
	/// </param>
	/// <param name="request">
	///		The body holding the exercise's new fields.
	/// </param>
	/// <param name="currentUser">
	///		The signed-in user, who must own the exercise.
	/// </param>
	/// <param name="dispatcher">
	///		The dispatcher that runs the command.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the request has no signed-in user's subject, which the fallback policy rules out.
	/// </exception>
	private static async Task<Results<Ok<ExerciseDto>, ValidationProblem, ProblemHttpResult>> UpdateExerciseAsync(
		string id,
		ExerciseRequest request,
		ICurrentUser currentUser,
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var ownerSubject = RequireSubject(currentUser);

		if (!Guid.TryParse(id, out var exerciseId))
		{
			return ExerciseNotFound();
		}

		var command = new UpdateExerciseCommand(
			exerciseId,
			ownerSubject,
			request.Name,
			request.Force,
			request.Level,
			request.Mechanic,
			request.Equipment,
			request.PrimaryMuscles,
			request.SecondaryMuscles,
			request.Instructions,
			request.Category);

		var result = await dispatcher.SendAsync(
			command,
			cancellationToken);

		if (!result.IsSuccess)
		{
			return result.Errors.ToProblem<Ok<ExerciseDto>>();
		}

		return TypedResults.Ok(result.Value!);
	}

	/// <summary>
	///		Dispatches <see cref="DeleteExerciseCommand"/> for the signed-in user and answers 204.
	///		A malformed id answers 404 without dispatching, and an exercise the user does not own answers 404.
	/// </summary>
	/// <param name="id">
	///		The route segment holding the exercise's id.
	/// </param>
	/// <param name="currentUser">
	///		The signed-in user, who must own the exercise.
	/// </param>
	/// <param name="dispatcher">
	///		The dispatcher that runs the command.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the request has no signed-in user's subject, which the fallback policy rules out.
	/// </exception>
	private static async Task<Results<NoContent, ValidationProblem, ProblemHttpResult>> DeleteExerciseAsync(
		string id,
		ICurrentUser currentUser,
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var ownerSubject = RequireSubject(currentUser);

		if (!Guid.TryParse(id, out var exerciseId))
		{
			return ExerciseNotFound();
		}

		var result = await dispatcher.SendAsync(
			new DeleteExerciseCommand(
				exerciseId,
				ownerSubject),
			cancellationToken);

		if (!result.IsSuccess)
		{
			return result.Errors.ToProblem<NoContent>();
		}

		return TypedResults.NoContent();
	}

	/// <summary>
	///		Returns the signed-in user's subject, which every exercise endpoint uses as the owner.
	/// </summary>
	/// <param name="currentUser">
	///		The signed-in user.
	/// </param>
	/// <returns>
	///		The subject.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	///		Thrown when there is no subject: the fallback policy admits only signed-in users, so reaching an endpoint without one is a defect, not a bad request.
	/// </exception>
	private static string RequireSubject(ICurrentUser currentUser) =>
		currentUser.Subject
			?? throw new InvalidOperationException("An exercise endpoint was reached with no signed-in user's subject.");

	/// <summary>
	///		Parses the optional source parameter, recording an error under its name when it is neither "catalog" nor "mine".
	/// </summary>
	/// <param name="value">
	///		The raw query value, or null when absent.
	/// </param>
	/// <param name="errors">
	///		The errors collected so far, keyed by parameter name.
	/// </param>
	/// <returns>
	///		The source, or <see cref="ExerciseSource.All"/> when the parameter is absent or invalid.
	/// </returns>
	private static ExerciseSource ParseSource(
		string? value,
		Dictionary<string, string[]> errors)
	{
		if (value is null)
		{
			return ExerciseSource.All;
		}

		if (string.Equals(
			value,
			CatalogSource,
			StringComparison.Ordinal))
		{
			return ExerciseSource.Catalog;
		}

		if (string.Equals(
			value,
			MineSource,
			StringComparison.Ordinal))
		{
			return ExerciseSource.Mine;
		}

		errors["source"] = [$"source must be {CatalogSource} or {MineSource}, or absent."];

		return ExerciseSource.All;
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
	///		Builds the 404 ProblemDetails answered when the id is malformed or the signed-in user can see, or own, no exercise with it.
	/// </summary>
	/// <returns>
	///		The 404 result.
	/// </returns>
	private static ProblemHttpResult ExerciseNotFound() =>
		TypedResults.Problem(
			detail: ExerciseErrors.NotFound.Description,
			statusCode: StatusCodes.Status404NotFound);
}
