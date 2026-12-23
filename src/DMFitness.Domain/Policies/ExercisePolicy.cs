namespace DMFitness.Domain.Policies;

/// <summary>
///		Defines the validation rules for the fields of a custom exercise.
///		Every method returns a <see cref="PolicyResult"/> and never throws, for any input including null.
///		The error of an invalid result begins with the camelCase name of the field it is about.
/// </summary>
public static class ExercisePolicy
{
	/// <summary>
	///		The greatest number of characters a name may have after trimming.
	/// </summary>
	public const int NameMaxLength = 100;

	/// <summary>
	///		The greatest number of characters an owner subject may have.
	///		OpenID Connect Core 1.0, section 2, limits the "sub" claim to 255 ASCII characters.
	/// </summary>
	public const int OwnerSubjectMaxLength = 255;

	/// <summary>
	///		The greatest number of steps the instructions may hold.
	/// </summary>
	public const int InstructionsMaxCount = 30;

	/// <summary>
	///		The greatest number of characters one instruction step may have, counted as given.
	/// </summary>
	public const int InstructionMaxLength = 1000;

	/// <summary>
	///		Validates the subject identifier of the user who owns a custom exercise.
	///		It is invalid when null, empty, whitespace or longer than <see cref="OwnerSubjectMaxLength"/> characters.
	/// </summary>
	/// <param name="ownerSubject">
	///		The owner's subject identifier to validate.
	/// </param>
	public static PolicyResult ValidateOwnerSubject(string? ownerSubject)
	{
		if (string.IsNullOrWhiteSpace(ownerSubject))
		{
			return PolicyResult.Invalid("ownerSubject must not be null, empty or whitespace.");
		}

		if (ownerSubject.Length > OwnerSubjectMaxLength)
		{
			return PolicyResult.Invalid($"ownerSubject must be at most {OwnerSubjectMaxLength} characters.");
		}

		return PolicyResult.Valid();
	}

	/// <summary>
	///		Validates an exercise name.
	///		It is invalid when null, empty or whitespace, or longer than <see cref="NameMaxLength"/> characters after trimming.
	/// </summary>
	/// <param name="name">
	///		The name to validate, as the caller supplied it.
	/// </param>
	public static PolicyResult ValidateName(string? name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return PolicyResult.Invalid("name must not be null, empty or whitespace.");
		}

		if (name.Trim().Length > NameMaxLength)
		{
			return PolicyResult.Invalid($"name must be at most {NameMaxLength} characters after trimming.");
		}

		return PolicyResult.Valid();
	}

	/// <summary>
	///		Validates a difficulty level.
	///		It is invalid when null or not one of <see cref="ExerciseVocabulary.Levels"/>.
	/// </summary>
	/// <param name="level">
	///		The level to validate.
	/// </param>
	public static PolicyResult ValidateLevel(string? level) =>
		ValidateRequiredValue(
			level,
			ExerciseVocabulary.Levels,
			"level");

	/// <summary>
	///		Validates a category.
	///		It is invalid when null or not one of <see cref="ExerciseVocabulary.Categories"/>.
	/// </summary>
	/// <param name="category">
	///		The category to validate.
	/// </param>
	public static PolicyResult ValidateCategory(string? category) =>
		ValidateRequiredValue(
			category,
			ExerciseVocabulary.Categories,
			"category");

	/// <summary>
	///		Validates a force.
	///		It is valid when null, and otherwise invalid when not one of <see cref="ExerciseVocabulary.Forces"/>.
	/// </summary>
	/// <param name="force">
	///		The force to validate.
	/// </param>
	public static PolicyResult ValidateForce(string? force) =>
		ValidateOptionalValue(
			force,
			ExerciseVocabulary.Forces,
			"force");

	/// <summary>
	///		Validates a mechanic.
	///		It is valid when null, and otherwise invalid when not one of <see cref="ExerciseVocabulary.Mechanics"/>.
	/// </summary>
	/// <param name="mechanic">
	///		The mechanic to validate.
	/// </param>
	public static PolicyResult ValidateMechanic(string? mechanic) =>
		ValidateOptionalValue(
			mechanic,
			ExerciseVocabulary.Mechanics,
			"mechanic");

	/// <summary>
	///		Validates an equipment value.
	///		It is valid when null, and otherwise invalid when not one of <see cref="ExerciseVocabulary.Equipment"/>.
	/// </summary>
	/// <param name="equipment">
	///		The equipment to validate.
	/// </param>
	public static PolicyResult ValidateEquipment(string? equipment) =>
		ValidateOptionalValue(
			equipment,
			ExerciseVocabulary.Equipment,
			"equipment");

	/// <summary>
	///		Validates the list of muscles an exercise mainly works.
	///		A null list is valid and means the empty list.
	///		It is invalid when an element is null or not one of <see cref="ExerciseVocabulary.Muscles"/>, or when a muscle appears more than once.
	/// </summary>
	/// <param name="primaryMuscles">
	///		The muscles to validate.
	/// </param>
	public static PolicyResult ValidatePrimaryMuscles(IReadOnlyList<string?>? primaryMuscles) =>
		ValidateMuscles(
			primaryMuscles,
			"primaryMuscles");

	/// <summary>
	///		Validates the list of muscles an exercise also works, with the same rules as <see cref="ValidatePrimaryMuscles"/>.
	///		A muscle that also appears in the primary muscles is valid here.
	/// </summary>
	/// <param name="secondaryMuscles">
	///		The muscles to validate.
	/// </param>
	public static PolicyResult ValidateSecondaryMuscles(IReadOnlyList<string?>? secondaryMuscles) =>
		ValidateMuscles(
			secondaryMuscles,
			"secondaryMuscles");

	/// <summary>
	///		Validates the steps for performing an exercise.
	///		A null list is valid and means the empty list.
	///		It is invalid when it holds more than <see cref="InstructionsMaxCount"/> steps, or a step is null, empty, whitespace or longer than <see cref="InstructionMaxLength"/> characters as given.
	/// </summary>
	/// <param name="instructions">
	///		The steps to validate.
	/// </param>
	public static PolicyResult ValidateInstructions(IReadOnlyList<string?>? instructions)
	{
		if (instructions is null)
		{
			return PolicyResult.Valid();
		}

		if (instructions.Count > InstructionsMaxCount)
		{
			return PolicyResult.Invalid($"instructions must hold at most {InstructionsMaxCount} steps.");
		}

		for (var index = 0; index < instructions.Count; index++)
		{
			var step = instructions[index];

			if (string.IsNullOrWhiteSpace(step))
			{
				return PolicyResult.Invalid($"instructions must not hold a null, empty or whitespace step; step {index + 1} is one.");
			}

			if (step.Length > InstructionMaxLength)
			{
				return PolicyResult.Invalid($"instructions must not hold a step longer than {InstructionMaxLength} characters; step {index + 1} has {step.Length}.");
			}
		}

		return PolicyResult.Valid();
	}

	private static PolicyResult ValidateRequiredValue(
		string? value,
		IReadOnlyList<string> vocabulary,
		string fieldName)
	{
		var isKnown = value is not null
			&& vocabulary.Contains(
				value,
				StringComparer.Ordinal);

		if (!isKnown)
		{
			return PolicyResult.Invalid($"{fieldName} must be one of: {string.Join(", ", vocabulary)}.");
		}

		return PolicyResult.Valid();
	}

	private static PolicyResult ValidateOptionalValue(
		string? value,
		IReadOnlyList<string> vocabulary,
		string fieldName)
	{
		if (value is null)
		{
			return PolicyResult.Valid();
		}

		var isKnown = vocabulary.Contains(
			value,
			StringComparer.Ordinal);

		if (!isKnown)
		{
			return PolicyResult.Invalid($"{fieldName} must be null or one of: {string.Join(", ", vocabulary)}.");
		}

		return PolicyResult.Valid();
	}

	private static PolicyResult ValidateMuscles(
		IReadOnlyList<string?>? muscles,
		string fieldName)
	{
		if (muscles is null)
		{
			return PolicyResult.Valid();
		}

		var seen = new HashSet<string>(StringComparer.Ordinal);

		foreach (var muscle in muscles)
		{
			if (muscle is null)
			{
				return PolicyResult.Invalid($"{fieldName} must not hold a null muscle.");
			}

			var isKnown = ExerciseVocabulary.Muscles.Contains(
				muscle,
				StringComparer.Ordinal);

			if (!isKnown)
			{
				return PolicyResult.Invalid($"{fieldName} must hold only these muscles: {string.Join(", ", ExerciseVocabulary.Muscles)}.");
			}

			if (!seen.Add(muscle))
			{
				return PolicyResult.Invalid($"{fieldName} must not list the same muscle more than once.");
			}
		}

		return PolicyResult.Valid();
	}
}
