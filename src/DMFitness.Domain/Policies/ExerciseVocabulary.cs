namespace DMFitness.Domain.Policies;

/// <summary>
///		Declares the values an exercise's muscle lists may hold.
///		They are the values the free-exercise-db seed data uses, all lowercase, and are compared ordinally.
/// </summary>
public static class ExerciseVocabulary
{
	/// <summary>
	///		Gets the muscles an exercise can work, in alphabetical order.
	/// </summary>
	public static IReadOnlyList<string> Muscles { get; } =
	[
		"abdominals",
		"abductors",
		"adductors",
		"biceps",
		"calves",
		"chest",
		"forearms",
		"glutes",
		"hamstrings",
		"lats",
		"lower back",
		"middle back",
		"neck",
		"quadriceps",
		"shoulders",
		"traps",
		"triceps"
	];
}
