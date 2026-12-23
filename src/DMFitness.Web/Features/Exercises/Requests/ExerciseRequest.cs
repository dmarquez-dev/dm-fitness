namespace DMFitness.Web.Features.Exercises.Requests;

/// <summary>
///		The JSON body of POST /api/exercises and PUT /api/exercises/{id}.
///		Every member is nullable so that a missing or null field reaches the command validator, which reports it under the field's name; unknown properties, an id or an owner among them, are ignored.
/// </summary>
/// <param name="Name">
///		The display name; required, 1 to 100 characters after trimming.
/// </param>
/// <param name="Force">
///		The force the exercise applies, or null.
/// </param>
/// <param name="Level">
///		The difficulty level; required.
/// </param>
/// <param name="Mechanic">
///		The mechanic of the exercise, or null.
/// </param>
/// <param name="Equipment">
///		The equipment the exercise needs, or null.
/// </param>
/// <param name="PrimaryMuscles">
///		The muscles the exercise mainly works; null means none.
/// </param>
/// <param name="SecondaryMuscles">
///		The muscles the exercise also works; null means none.
/// </param>
/// <param name="Instructions">
///		The steps for performing the exercise, in order; null means none.
/// </param>
/// <param name="Category">
///		The category; required.
/// </param>
public sealed record ExerciseRequest(
	string? Name,
	string? Force,
	string? Level,
	string? Mechanic,
	string? Equipment,
	IReadOnlyList<string?>? PrimaryMuscles,
	IReadOnlyList<string?>? SecondaryMuscles,
	IReadOnlyList<string?>? Instructions,
	string? Category);
