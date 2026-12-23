namespace DMFitness.Application.Features.Exercises.DTOs;

/// <summary>
///		The normalised filters and paging of an exercise list request, as the read repository receives them.
///		Every optional string member is trimmed, and is null when the request left it empty or whitespace.
/// </summary>
/// <param name="OwnerSubject">
///		The DM Auth subject identifier ("sub") of the caller, whose custom exercises the list may hold.
/// </param>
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
/// <param name="Source">
///		Whether the list holds the catalog and the caller's custom exercises, the catalog only, or the caller's custom exercises only.
/// </param>
/// <param name="Page">
///		The one-based number of the page to return.
/// </param>
/// <param name="PageSize">
///		The largest number of items the page holds.
/// </param>
public record ExerciseListCriteria(
	string OwnerSubject,
	string? Search,
	string? Muscle,
	string? Equipment,
	string? Level,
	string? Category,
	ExerciseSource Source,
	int Page,
	int PageSize);
