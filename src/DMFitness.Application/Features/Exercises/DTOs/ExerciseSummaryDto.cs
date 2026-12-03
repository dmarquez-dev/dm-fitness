namespace DMFitness.Application.Features.Exercises.DTOs;

/// <summary>
///		The fields of one exercise shown in a catalog list.
/// </summary>
/// <param name="Id">
///		The identifier of the exercise.
/// </param>
/// <param name="Name">
///		The display name of the exercise.
/// </param>
/// <param name="Level">
///		The difficulty level of the exercise.
/// </param>
/// <param name="Category">
///		The category of the exercise.
/// </param>
/// <param name="Equipment">
///		The equipment the exercise needs, or null when it has none recorded.
/// </param>
/// <param name="PrimaryMuscles">
///		The muscles the exercise mainly works, in their stored order.
/// </param>
public record ExerciseSummaryDto(
	Guid Id,
	string Name,
	string Level,
	string Category,
	string? Equipment,
	IReadOnlyList<string> PrimaryMuscles);
