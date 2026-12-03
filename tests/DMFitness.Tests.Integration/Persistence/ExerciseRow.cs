namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		One row of dbo.Exercises, as <see cref="ExerciseTable"/> reads it.
/// </summary>
/// <param name="Id">
///		The row's primary key.
/// </param>
/// <param name="CreatedAt">
///		The row's creation time.
/// </param>
/// <param name="Fields">
///		The row's ten data fields.
/// </param>
public sealed record ExerciseRow(
	Guid Id,
	DateTimeOffset CreatedAt,
	ExerciseFields Fields);
