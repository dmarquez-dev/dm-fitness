namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		The shape of one column of dbo.Exercises, as sys.columns states it.
/// </summary>
/// <param name="Name">
///		The column's name.
/// </param>
/// <param name="Type">
///		The name of the column's system type, for example "nvarchar".
/// </param>
/// <param name="MaxLength">
///		The maximum length in characters for a character type, -1 for "max", and the storage size in bytes for any other type.
/// </param>
/// <param name="IsNullable">
///		Whether the column accepts null.
/// </param>
/// <param name="Collation">
///		The column's collation, or null for a type that has none.
/// </param>
public sealed record ExerciseColumn(
	string Name,
	string Type,
	int MaxLength,
	bool IsNullable,
	string? Collation);
