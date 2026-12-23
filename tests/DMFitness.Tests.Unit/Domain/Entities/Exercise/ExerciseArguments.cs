using ExerciseEntity = DMFitness.Domain.Entities.Exercise.Exercise;

namespace DMFitness.Tests.Unit.Domain.Entities.Exercise;

// The fields CreateCustom and Update share, so a test can vary one of them with a "with" expression
// and pass the same set to either method.
public sealed record ExerciseArguments(
	string Name,
	string? Force,
	string Level,
	string? Mechanic,
	string? Equipment,
	IReadOnlyList<string> PrimaryMuscles,
	IReadOnlyList<string> SecondaryMuscles,
	IReadOnlyList<string> Instructions,
	string Category)
{
	public static ExerciseArguments First { get; } = new(
		"Cable Fly",
		"push",
		"beginner",
		"isolation",
		"cable",
		["chest"],
		["shoulders"],
		["Stand between the pulleys.", "Bring the handles together."],
		"strength");

	public static ExerciseArguments Second { get; } = new(
		"Kettlebell Swing",
		"pull",
		"intermediate",
		"compound",
		"kettlebells",
		["glutes", "hamstrings"],
		["lower back", "forearms"],
		["Hinge at the hips.", "Drive the hips forward.", "Let the bell fall back."],
		"powerlifting");

	public ExerciseEntity CreateCustom(string ownerSubject) =>
		ExerciseEntity.CreateCustom(
			ownerSubject,
			Name,
			Force,
			Level,
			Mechanic,
			Equipment,
			PrimaryMuscles,
			SecondaryMuscles,
			Instructions,
			Category);

	public void Update(ExerciseEntity exercise) =>
		exercise.Update(
			Name,
			Force,
			Level,
			Mechanic,
			Equipment,
			PrimaryMuscles,
			SecondaryMuscles,
			Instructions,
			Category);
}
