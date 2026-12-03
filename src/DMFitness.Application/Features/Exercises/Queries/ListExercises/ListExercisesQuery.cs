using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Exercises.DTOs;

namespace DMFitness.Application.Features.Exercises.Queries.ListExercises;

/// <summary>
///		Requests one page of the exercise catalog, filtered by the given criteria.
///		String members carry the values as the HTTP request supplied them, and are null when absent.
/// </summary>
/// <param name="Search">
///		The text to search exercise names for, or null for no search.
/// </param>
/// <param name="Muscle">
///		The muscle to filter by, or null for no muscle filter.
/// </param>
/// <param name="Equipment">
///		The equipment to filter by, or null for no equipment filter.
/// </param>
/// <param name="Level">
///		The difficulty level to filter by, or null for no level filter.
/// </param>
/// <param name="Category">
///		The category to filter by, or null for no category filter.
/// </param>
/// <param name="Page">
///		The one-based number of the page to return.
/// </param>
/// <param name="PageSize">
///		The largest number of items the page holds.
/// </param>
public record ListExercisesQuery(
	string? Search,
	string? Muscle,
	string? Equipment,
	string? Level,
	string? Category,
	int Page,
	int PageSize)
		: IQuery<ExercisePageDto>;
