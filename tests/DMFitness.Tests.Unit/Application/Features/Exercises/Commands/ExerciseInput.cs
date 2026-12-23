using System.Text.Json;
using DMFitness.Domain.Policies;

namespace DMFitness.Tests.Unit.Application.Features.Exercises.Commands;

/// <summary>
///		The nine fields of a create or update command, with a valid baseline and one named invalid variant per field rule.
///		Variants are named so that theory cases stay serializable.
/// </summary>
internal sealed record ExerciseInput(
	string? Name,
	string? Force,
	string? Level,
	string? Mechanic,
	string? Equipment,
	IReadOnlyList<string?>? PrimaryMuscles,
	IReadOnlyList<string?>? SecondaryMuscles,
	IReadOnlyList<string?>? Instructions,
	string? Category)
{
	/// <summary>
	///		The contract key of every field, in the order of the request body.
	/// </summary>
	public static IReadOnlyList<string> FieldKeys { get; } =
	[
		"name",
		"force",
		"level",
		"mechanic",
		"equipment",
		"primaryMuscles",
		"secondaryMuscles",
		"instructions",
		"category"
	];

	public static ExerciseInput Valid { get; } = new(
		"  Banded Hip Thrust  ",
		"push",
		"beginner",
		"compound",
		"bands",
		["glutes"],
		["hamstrings"],
		["Lie back on a bench.", "Drive your hips up."],
		"strength");

	public static ExerciseInput RequiredOnly { get; } = new(
		"Banded Hip Thrust",
		null,
		"beginner",
		null,
		null,
		null,
		null,
		null,
		"strength");

	public static ExerciseInput AllNineInvalid { get; } = new(
		"   ",
		"pulling",
		"Beginner",
		"compoundish",
		"rope",
		["wings"],
		["biceps", "biceps"],
		[""],
		"yoga");

	/// <summary>
	///		The cases of the invalid variants: the variant's name and the contract key its failure is reported under.
	/// </summary>
	public static TheoryData<string, string> InvalidCases { get; } = new()
	{
		{ "MissingName", "name" },
		{ "BlankName", "name" },
		{ "NameTooLongAfterTrimming", "name" },
		{ "MissingLevel", "level" },
		{ "LevelOutsideVocabulary", "level" },
		{ "MissingCategory", "category" },
		{ "CategoryOutsideVocabulary", "category" },
		{ "ForceOutsideVocabulary", "force" },
		{ "MechanicOutsideVocabulary", "mechanic" },
		{ "EquipmentOutsideVocabulary", "equipment" },
		{ "PrimaryMuscleOutsideVocabulary", "primaryMuscles" },
		{ "PrimaryMuscleRepeated", "primaryMuscles" },
		{ "SecondaryMuscleOutsideVocabulary", "secondaryMuscles" },
		{ "SecondaryMuscleRepeated", "secondaryMuscles" },
		{ "TooManyInstructions", "instructions" },
		{ "BlankInstruction", "instructions" },
		{ "NullInstruction", "instructions" },
		{ "InstructionTooLong", "instructions" }
	};

	/// <summary>
	///		Returns the valid baseline with the one field the named case breaks.
	/// </summary>
	public static ExerciseInput Invalid(string caseName) =>
		caseName switch
		{
			"MissingName" => Valid with { Name = null },
			"BlankName" => Valid with { Name = " \t " },
			"NameTooLongAfterTrimming" => Valid with { Name = " " + new string('a', ExercisePolicy.NameMaxLength + 1) + " " },
			"MissingLevel" => Valid with { Level = null },
			"LevelOutsideVocabulary" => Valid with { Level = "Beginner" },
			"MissingCategory" => Valid with { Category = null },
			"CategoryOutsideVocabulary" => Valid with { Category = "Strength" },
			"ForceOutsideVocabulary" => Valid with { Force = "pulling" },
			"MechanicOutsideVocabulary" => Valid with { Mechanic = "" },
			"EquipmentOutsideVocabulary" => Valid with { Equipment = "rope" },
			"PrimaryMuscleOutsideVocabulary" => Valid with { PrimaryMuscles = ["glutes", "wings"] },
			"PrimaryMuscleRepeated" => Valid with { PrimaryMuscles = ["glutes", "glutes"] },
			"SecondaryMuscleOutsideVocabulary" => Valid with { SecondaryMuscles = ["Hamstrings"] },
			"SecondaryMuscleRepeated" => Valid with { SecondaryMuscles = ["hamstrings", "calves", "hamstrings"] },
			"TooManyInstructions" => Valid with { Instructions = [.. Enumerable.Repeat("Repeat.", ExercisePolicy.InstructionsMaxCount + 1)] },
			"BlankInstruction" => Valid with { Instructions = ["Lie back on a bench.", "   "] },
			"NullInstruction" => Valid with { Instructions = ["Lie back on a bench.", null] },
			"InstructionTooLong" => Valid with { Instructions = [new string('a', ExercisePolicy.InstructionMaxLength + 1)] },
			_ => throw new ArgumentOutOfRangeException(
				nameof(caseName),
				caseName,
				"Unknown invalid case.")
		};

	/// <summary>
	///		Returns the contract key a validation failure's property name maps to: its camelCase form.
	/// </summary>
	public static string ContractKey(string propertyName) =>
		JsonNamingPolicy.CamelCase.ConvertName(propertyName);
}
