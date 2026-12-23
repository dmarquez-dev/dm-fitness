namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		The columns of one row of dbo.Exercises that every schema from the migration AddCustomExercises on has, as <see cref="ExerciseTable"/> reads them, catalog and custom rows alike.
///		After the latest migration these are every column of the row.
///		The list columns keep their stored JSON text, so two values are equal exactly when the stored rows are.
/// </summary>
/// <param name="Id">
///		The row's primary key.
/// </param>
/// <param name="CreatedAt">
///		The row's creation time.
/// </param>
/// <param name="UpdatedAt">
///		The row's last modification time, or null.
/// </param>
/// <param name="OwnerSubject">
///		The owner's subject identifier, or null for a catalog row.
/// </param>
/// <param name="SourceId">
///		The catalog slug, or null for a custom row.
/// </param>
/// <param name="Name">
///		The exercise's name.
/// </param>
/// <param name="PrimaryMuscles">
///		The primary muscles, as stored JSON text.
/// </param>
/// <param name="SecondaryMuscles">
///		The secondary muscles, as stored JSON text.
/// </param>
/// <param name="Instructions">
///		The instructions, as stored JSON text.
/// </param>
public sealed record StoredExercise(
	Guid Id,
	DateTimeOffset CreatedAt,
	DateTimeOffset? UpdatedAt,
	string? OwnerSubject,
	string? SourceId,
	string Name,
	string PrimaryMuscles,
	string SecondaryMuscles,
	string Instructions);
