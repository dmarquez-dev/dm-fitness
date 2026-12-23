using DMFitness.Application.Common.Results;

namespace DMFitness.Application.Features.Exercises;

/// <summary>
///		The expected failures of the exercise commands, whose descriptions are the details the HTTP responses carry.
/// </summary>
public static class ExerciseErrors
{
	/// <summary>
	///		Gets the failure returned when the caller owns no custom exercise with the requested identifier.
	///		A catalog exercise, another user's custom exercise and an unknown identifier all produce it, so none can be told apart.
	/// </summary>
	public static Error NotFound { get; } = new(
		"Exercise.NotFound",
		"Exercise not found.",
		ErrorType.NotFound);

	/// <summary>
	///		Gets the failure returned when another custom exercise of the caller's already has the name, ignoring letter case.
	/// </summary>
	public static Error NameConflict { get; } = new(
		"Exercise.NameConflict",
		"You already have a custom exercise with this name.",
		ErrorType.Conflict);
}
