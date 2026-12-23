using ExerciseEntity = DMFitness.Domain.Entities.Exercise.Exercise;

namespace DMFitness.Tests.Unit.Domain.Entities.Exercise;

// The fields CreateCustom and Update share, so a test can vary one of them with a "with" expression
// and pass the same set to either method.
public sealed record ExerciseArguments(
	string Name,
	IReadOnlyList<string> PrimaryMuscles,
	IReadOnlyList<string> SecondaryMuscles,
	IReadOnlyList<string> Instructions)
{
	public static ExerciseArguments First { get; } = new(
		"Cable Fly",
		["chest"],
		["shoulders"],
		["Stand between the pulleys.", "Bring the handles together."]);

	public static ExerciseArguments Second { get; } = new(
		"Kettlebell Swing",
		["glutes", "hamstrings"],
		["lower back", "forearms"],
		["Hinge at the hips.", "Drive the hips forward.", "Let the bell fall back."]);

	public ExerciseEntity CreateCustom(string ownerSubject) =>
		ExerciseEntity.CreateCustom(
			ownerSubject,
			Name,
			PrimaryMuscles,
			SecondaryMuscles,
			Instructions);

	public void Update(ExerciseEntity exercise) =>
		exercise.Update(
			Name,
			PrimaryMuscles,
			SecondaryMuscles,
			Instructions);
}
