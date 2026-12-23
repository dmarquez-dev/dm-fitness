namespace DMFitness.Application.Features.Exercises.DTOs;

/// <summary>
///		Every field of one exercise, a catalog exercise or a custom exercise of the caller's.
///		It never carries the owner of a custom exercise.
/// </summary>
/// <param name="Id">
///		The identifier of the exercise.
/// </param>
/// <param name="Name">
///		The display name of the exercise.
/// </param>
/// <param name="Force">
///		The force the exercise applies, or null when it has none recorded.
/// </param>
/// <param name="Level">
///		The difficulty level of the exercise.
/// </param>
/// <param name="Mechanic">
///		The mechanic of the exercise, or null when it has none recorded.
/// </param>
/// <param name="Equipment">
///		The equipment the exercise needs, or null when it has none recorded.
/// </param>
/// <param name="PrimaryMuscles">
///		The muscles the exercise mainly works, in their stored order.
/// </param>
/// <param name="SecondaryMuscles">
///		The muscles the exercise also works, in their stored order.
/// </param>
/// <param name="Instructions">
///		The steps for performing the exercise, in order.
/// </param>
/// <param name="Category">
///		The category of the exercise.
/// </param>
/// <param name="IsCustom">
///		True for a custom exercise a user owns, false for a catalog exercise.
/// </param>
public record ExerciseDto(
	Guid Id,
	string Name,
	string? Force,
	string Level,
	string? Mechanic,
	string? Equipment,
	IReadOnlyList<string> PrimaryMuscles,
	IReadOnlyList<string> SecondaryMuscles,
	IReadOnlyList<string> Instructions,
	string Category,
	bool IsCustom);
