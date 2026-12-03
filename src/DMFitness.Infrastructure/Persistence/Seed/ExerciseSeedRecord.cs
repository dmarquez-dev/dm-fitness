namespace DMFitness.Infrastructure.Persistence.Seed;

/// <summary>
///		One record of the vendored free-exercise-db seed file, as it is written in the JSON.
///		Every member is nullable because the file is external data; the <see cref="Domain.Entities.Exercise.Exercise"/> constructor decides what is valid.
/// </summary>
/// <param name="Id">
///		The record's slug, stored as the exercise's source identifier.
/// </param>
/// <param name="Name">
///		The display name of the exercise.
/// </param>
/// <param name="Force">
///		The force the exercise applies, or null.
/// </param>
/// <param name="Level">
///		The difficulty level of the exercise.
/// </param>
/// <param name="Mechanic">
///		The mechanic of the exercise, or null.
/// </param>
/// <param name="Equipment">
///		The equipment the exercise needs, or null.
/// </param>
/// <param name="PrimaryMuscles">
///		The muscles the exercise mainly works.
/// </param>
/// <param name="SecondaryMuscles">
///		The muscles the exercise also works.
/// </param>
/// <param name="Instructions">
///		The steps for performing the exercise, in order.
/// </param>
/// <param name="Category">
///		The category of the exercise.
/// </param>
internal sealed record ExerciseSeedRecord(
	string? Id,
	string? Name,
	string? Force,
	string? Level,
	string? Mechanic,
	string? Equipment,
	List<string>? PrimaryMuscles,
	List<string>? SecondaryMuscles,
	List<string>? Instructions,
	string? Category);
