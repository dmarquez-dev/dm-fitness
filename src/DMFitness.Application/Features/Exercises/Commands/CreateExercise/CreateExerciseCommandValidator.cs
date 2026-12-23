using DMFitness.Domain.Policies;
using FluentValidation;

namespace DMFitness.Application.Features.Exercises.Commands.CreateExercise;

/// <summary>
///		Validates a <see cref="CreateExerciseCommand"/> with the rules of <see cref="ExercisePolicy"/>, reporting every failing field under its property name.
/// </summary>
public sealed class CreateExerciseCommandValidator
	: AbstractValidator<CreateExerciseCommand>
{
	/// <summary>
	///		Initializes a new instance of <see cref="CreateExerciseCommandValidator"/> with one policy rule for the owner and for each of the nine fields.
	/// </summary>
	public CreateExerciseCommandValidator()
	{
		RuleFor(command =>
			command.OwnerSubject)
			.SatisfiesPolicy(ExercisePolicy.ValidateOwnerSubject);

		RuleFor(command =>
			command.Name)
			.SatisfiesPolicy(ExercisePolicy.ValidateName);

		RuleFor(command =>
			command.Force)
			.SatisfiesPolicy(ExercisePolicy.ValidateForce);

		RuleFor(command =>
			command.Level)
			.SatisfiesPolicy(ExercisePolicy.ValidateLevel);

		RuleFor(command =>
			command.Mechanic)
			.SatisfiesPolicy(ExercisePolicy.ValidateMechanic);

		RuleFor(command =>
			command.Equipment)
			.SatisfiesPolicy(ExercisePolicy.ValidateEquipment);

		RuleFor(command =>
			command.PrimaryMuscles)
			.SatisfiesPolicy(ExercisePolicy.ValidatePrimaryMuscles);

		RuleFor(command =>
			command.SecondaryMuscles)
			.SatisfiesPolicy(ExercisePolicy.ValidateSecondaryMuscles);

		RuleFor(command =>
			command.Instructions)
			.SatisfiesPolicy(ExercisePolicy.ValidateInstructions);

		RuleFor(command =>
			command.Category)
			.SatisfiesPolicy(ExercisePolicy.ValidateCategory);
	}
}
