namespace DMFitness.Application.Features.Exercises.DTOs;

/// <summary>
///		One page of the exercises that match a catalog list request.
/// </summary>
/// <param name="Items">
///		The exercises on this page, which is empty when nothing matches.
/// </param>
/// <param name="Page">
///		The one-based number of this page, echoing the request.
/// </param>
/// <param name="PageSize">
///		The largest number of items a page holds, echoing the request.
/// </param>
/// <param name="TotalCount">
///		The number of exercises that match the request across every page.
/// </param>
public record ExercisePageDto(
	IReadOnlyList<ExerciseSummaryDto> Items,
	int Page,
	int PageSize,
	int TotalCount);
