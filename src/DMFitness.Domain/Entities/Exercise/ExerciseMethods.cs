using DMFitness.Domain.Exceptions;
using DMFitness.Domain.Policies;

namespace DMFitness.Domain.Entities.Exercise;

public sealed partial class Exercise
{
	/// <summary>
	///		Creates a custom exercise owned by one user.
	///		Every rule of <see cref="ExercisePolicy"/> is applied, the owner's included, and the name is stored trimmed while every other value is stored as given.
	///		The new exercise has no <see cref="SourceId"/> and no <see cref="AuditableEntity.UpdatedAt"/>, and its identifier is left empty for the persistence layer to generate.
	/// </summary>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the user who owns the exercise.
	/// </param>
	/// <param name="name">
	///		The display name of the exercise, which is stored trimmed.
	/// </param>
	/// <param name="force">
	///		The force the exercise applies, or null when none applies.
	/// </param>
	/// <param name="level">
	///		The difficulty level of the exercise.
	/// </param>
	/// <param name="mechanic">
	///		The mechanic of the exercise, or null when none applies.
	/// </param>
	/// <param name="equipment">
	///		The equipment the exercise needs, or null when none applies.
	/// </param>
	/// <param name="primaryMuscles">
	///		The muscles the exercise mainly works.
	/// </param>
	/// <param name="secondaryMuscles">
	///		The muscles the exercise also works.
	/// </param>
	/// <param name="instructions">
	///		The steps for performing the exercise, in order.
	/// </param>
	/// <param name="category">
	///		The category of the exercise.
	/// </param>
	/// <returns>
	///		The new custom exercise.
	/// </returns>
	/// <exception cref="DomainException">
	///		Thrown when a value breaks a rule of <see cref="ExercisePolicy"/>, carrying the first failing rule's error, which names the field.
	///		Also thrown when <paramref name="primaryMuscles"/>, <paramref name="secondaryMuscles"/> or <paramref name="instructions"/> is null, naming the list.
	/// </exception>
	public static Exercise CreateCustom(
		string ownerSubject,
		string name,
		string? force,
		string level,
		string? mechanic,
		string? equipment,
		IReadOnlyList<string> primaryMuscles,
		IReadOnlyList<string> secondaryMuscles,
		IReadOnlyList<string> instructions,
		string category)
	{
		Require(ExercisePolicy.ValidateOwnerSubject(ownerSubject));

		ValidateFields(
			name,
			force,
			level,
			mechanic,
			equipment,
			primaryMuscles,
			secondaryMuscles,
			instructions,
			category);

		var exercise = new Exercise(
			name.Trim(),
			force,
			level,
			mechanic,
			equipment,
			primaryMuscles,
			secondaryMuscles,
			instructions,
			category);

		exercise.OwnerSubject = ownerSubject;

		return exercise;
	}

	/// <summary>
	///		Replaces every field of a custom exercise except its owner, with the same rules, trimming and exceptions as <see cref="CreateCustom"/>, and records the modification time.
	///		<see cref="OwnerSubject"/>, <see cref="SourceId"/>, the identifier and the creation time are left unchanged.
	///		Nothing changes when an exception is thrown.
	/// </summary>
	/// <param name="name">
	///		The new display name of the exercise, which is stored trimmed.
	/// </param>
	/// <param name="force">
	///		The new force the exercise applies, or null when none applies.
	/// </param>
	/// <param name="level">
	///		The new difficulty level of the exercise.
	/// </param>
	/// <param name="mechanic">
	///		The new mechanic of the exercise, or null when none applies.
	/// </param>
	/// <param name="equipment">
	///		The new equipment the exercise needs, or null when none applies.
	/// </param>
	/// <param name="primaryMuscles">
	///		The new muscles the exercise mainly works.
	/// </param>
	/// <param name="secondaryMuscles">
	///		The new muscles the exercise also works.
	/// </param>
	/// <param name="instructions">
	///		The new steps for performing the exercise, in order.
	/// </param>
	/// <param name="category">
	///		The new category of the exercise.
	/// </param>
	/// <exception cref="DomainException">
	///		Thrown when the exercise is a catalog exercise, which has no owner and cannot be edited.
	///		Also thrown when a value breaks a rule of <see cref="ExercisePolicy"/>, carrying the first failing rule's error, which names the field.
	///		Also thrown when <paramref name="primaryMuscles"/>, <paramref name="secondaryMuscles"/> or <paramref name="instructions"/> is null, naming the list.
	/// </exception>
	public void Update(
		string name,
		string? force,
		string level,
		string? mechanic,
		string? equipment,
		IReadOnlyList<string> primaryMuscles,
		IReadOnlyList<string> secondaryMuscles,
		IReadOnlyList<string> instructions,
		string category)
	{
		if (OwnerSubject is null)
		{
			throw new DomainException("A catalog exercise cannot be edited; only a custom exercise can.");
		}

		ValidateFields(
			name,
			force,
			level,
			mechanic,
			equipment,
			primaryMuscles,
			secondaryMuscles,
			instructions,
			category);

		Name = name.Trim();
		Force = force;
		Level = level;
		Mechanic = mechanic;
		Equipment = equipment;
		PrimaryMuscles = primaryMuscles;
		SecondaryMuscles = secondaryMuscles;
		Instructions = instructions;
		Category = category;

		Touch();
	}

	private static void ValidateFields(
		string name,
		string? force,
		string level,
		string? mechanic,
		string? equipment,
		IReadOnlyList<string> primaryMuscles,
		IReadOnlyList<string> secondaryMuscles,
		IReadOnlyList<string> instructions,
		string category)
	{
		Require(ExercisePolicy.ValidateName(name));
		Require(ExercisePolicy.ValidateLevel(level));
		Require(ExercisePolicy.ValidateCategory(category));
		Require(ExercisePolicy.ValidateForce(force));
		Require(ExercisePolicy.ValidateMechanic(mechanic));
		Require(ExercisePolicy.ValidateEquipment(equipment));

		RequireList(
			primaryMuscles,
			nameof(primaryMuscles));

		Require(ExercisePolicy.ValidatePrimaryMuscles(primaryMuscles));

		RequireList(
			secondaryMuscles,
			nameof(secondaryMuscles));

		Require(ExercisePolicy.ValidateSecondaryMuscles(secondaryMuscles));

		RequireList(
			instructions,
			nameof(instructions));

		Require(ExercisePolicy.ValidateInstructions(instructions));
	}

	private static void Require(PolicyResult result)
	{
		if (!result.IsValid)
		{
			throw new DomainException(result.Error);
		}
	}

	// The policy treats a null list as the empty list, so a caller that passes null is a defect
	// the policy cannot report; the entity rejects it here instead of storing null.
	private static void RequireList(
		IReadOnlyList<string>? value,
		string parameterName)
	{
		if (value is null)
		{
			throw new DomainException($"{parameterName} must not be null.");
		}
	}
}
