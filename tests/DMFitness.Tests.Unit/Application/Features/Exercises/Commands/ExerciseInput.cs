using System.Text.Json;
using DMFitness.Domain.Policies;

namespace DMFitness.Tests.Unit.Application.Features.Exercises.Commands;

/// <summary>
///		The four fields of a create or update command, with a valid baseline and one named invalid variant per field rule.
///		Variants are named so that theory cases stay serializable.
/// </summary>
internal sealed record ExerciseInput(
	string? Name,
	IReadOnlyList<string?>? PrimaryMuscles,
	IReadOnlyList<string?>? SecondaryMuscles,
	IReadOnlyList<string?>? Instructions)
{
	/// <summary>
	///		The contract key of every field, in the order of the request body.
	/// </summary>
	public static IReadOnlyList<string> FieldKeys { get; } =
	[
		"name",
		"primaryMuscles",
		"secondaryMuscles",
		"instructions"
	];

	public static ExerciseInput Valid { get; } = new(
		"  Banded Hip Thrust  ",
		["glutes"],
		["hamstrings"],
		["Lie back on a bench.", "Drive your hips up."]);

	public static ExerciseInput NameOnly { get; } = new(
		"Banded Hip Thrust",
		null,
		null,
		null);

	public static ExerciseInput AllFourInvalid { get; } = new(
		"   ",
		["wings"],
		["biceps", "biceps"],
		[""]);

	/// <summary>
	///		The cases of the invalid variants: the variant's name and the contract key its failure is reported under.
	/// </summary>
	public static TheoryData<string, string> InvalidCases { get; } = new()
	{
		{ "MissingName", "name" },
		{ "BlankName", "name" },
		{ "NameTooLongAfterTrimming", "name" },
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
