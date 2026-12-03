namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		The ten data fields of a catalog exercise, as the seed file states them and as dbo.Exercises stores them.
///		Tests compare these values field for field, nulls and list order included.
/// </summary>
/// <param name="SourceId">
///		The seed record's id, stored as the row's SourceId.
/// </param>
/// <param name="Name">
///		The exercise's name.
/// </param>
/// <param name="Force">
///		The force, or null.
/// </param>
/// <param name="Level">
///		The level.
/// </param>
/// <param name="Mechanic">
///		The mechanic, or null.
/// </param>
/// <param name="Equipment">
///		The equipment, or null.
/// </param>
/// <param name="PrimaryMuscles">
///		The primary muscles, in order.
/// </param>
/// <param name="SecondaryMuscles">
///		The secondary muscles, in order.
/// </param>
/// <param name="Instructions">
///		The instructions, in order.
/// </param>
/// <param name="Category">
///		The category.
/// </param>
public sealed record ExerciseFields(
	string SourceId,
	string Name,
	string? Force,
	string Level,
	string? Mechanic,
	string? Equipment,
	IReadOnlyList<string> PrimaryMuscles,
	IReadOnlyList<string> SecondaryMuscles,
	IReadOnlyList<string> Instructions,
	string Category);
