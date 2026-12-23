namespace DMFitness.Domain.Policies;

/// <summary>
///		Declares the values an exercise's enumerated fields may take.
///		They are the values the free-exercise-db seed data uses, all lowercase, and are compared ordinally.
/// </summary>
public static class ExerciseVocabulary
{
	/// <summary>
	///		Gets the difficulty levels, from easiest to hardest.
	/// </summary>
	public static IReadOnlyList<string> Levels { get; } =
	[
		"beginner",
		"intermediate",
		"expert"
	];

	/// <summary>
	///		Gets the categories, in alphabetical order.
	/// </summary>
	public static IReadOnlyList<string> Categories { get; } =
	[
		"cardio",
		"olympic weightlifting",
		"plyometrics",
		"powerlifting",
		"strength",
		"stretching",
		"strongman"
	];

	/// <summary>
	///		Gets the forces an exercise can apply, in alphabetical order.
	/// </summary>
	public static IReadOnlyList<string> Forces { get; } =
	[
		"pull",
		"push",
		"static"
	];

	/// <summary>
	///		Gets the mechanics, in alphabetical order.
	/// </summary>
	public static IReadOnlyList<string> Mechanics { get; } =
	[
		"compound",
		"isolation"
	];

	/// <summary>
	///		Gets the kinds of equipment, in alphabetical order.
	/// </summary>
	public static IReadOnlyList<string> Equipment { get; } =
	[
		"bands",
		"barbell",
		"body only",
		"cable",
		"dumbbell",
		"e-z curl bar",
		"exercise ball",
		"foam roll",
		"kettlebells",
		"machine",
		"medicine ball",
		"other"
	];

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
