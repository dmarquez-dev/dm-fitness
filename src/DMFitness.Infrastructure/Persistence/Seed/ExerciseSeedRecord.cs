namespace DMFitness.Infrastructure.Persistence.Seed;

/// <summary>
///		The members of one record of the vendored free-exercise-db seed file that the catalog stores, as they are written in the JSON.
///		The record's other properties are not read.
///		Every member is nullable because the file is external data; the <see cref="Domain.Entities.Exercise.Exercise"/> constructor decides what is valid.
/// </summary>
/// <param name="Id">
///		The record's slug, stored as the exercise's source identifier.
/// </param>
/// <param name="Name">
///		The display name of the exercise.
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
internal sealed record ExerciseSeedRecord(
	string? Id,
	string? Name,
	List<string>? PrimaryMuscles,
	List<string>? SecondaryMuscles,
	List<string>? Instructions);
