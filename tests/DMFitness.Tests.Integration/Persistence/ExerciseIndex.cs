namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		The shape of one index of dbo.Exercises, as sys.indexes and sys.index_columns state it.
/// </summary>
/// <param name="Name">
///		The index's name.
/// </param>
/// <param name="IsUnique">
///		Whether the index is unique.
/// </param>
/// <param name="Filter">
///		The filter definition as SQL Server stores it, or null for an unfiltered index.
/// </param>
/// <param name="KeyColumns">
///		The key columns, in key order.
/// </param>
/// <param name="IncludedColumns">
///		The included columns, in name order.
/// </param>
public sealed record ExerciseIndex(
	string Name,
	bool IsUnique,
	string? Filter,
	IReadOnlyList<string> KeyColumns,
	IReadOnlyList<string> IncludedColumns);
