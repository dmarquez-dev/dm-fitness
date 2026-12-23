namespace DMFitness.Application.Features.Exercises.DTOs;

/// <summary>
///		Selects which exercises an exercise list holds.
/// </summary>
public enum ExerciseSource
{
	/// <summary>
	///		The catalog exercises and the caller's own custom exercises.
	/// </summary>
	All,

	/// <summary>
	///		The catalog exercises only.
	/// </summary>
	Catalog,

	/// <summary>
	///		The caller's own custom exercises only.
	/// </summary>
	Mine
}
