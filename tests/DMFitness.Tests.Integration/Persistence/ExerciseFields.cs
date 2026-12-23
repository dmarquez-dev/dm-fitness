namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		The five data fields of a catalog exercise, as the seed file states them and as dbo.Exercises stores them.
///		Tests compare these values field for field, list order included.
/// </summary>
/// <param name="SourceId">
///		The seed record's id, stored as the row's SourceId.
/// </param>
/// <param name="Name">
///		The exercise's name.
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
public sealed record ExerciseFields(
	string SourceId,
	string Name,
	IReadOnlyList<string> PrimaryMuscles,
	IReadOnlyList<string> SecondaryMuscles,
	IReadOnlyList<string> Instructions);
