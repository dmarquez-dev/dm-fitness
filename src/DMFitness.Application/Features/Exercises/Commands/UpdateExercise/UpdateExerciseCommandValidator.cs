using DMFitness.Domain.Policies;
using FluentValidation;

namespace DMFitness.Application.Features.Exercises.Commands.UpdateExercise;

/// <summary>
///		Validates an <see cref="UpdateExerciseCommand"/> with the rules of <see cref="ExercisePolicy"/>, reporting every failing field under its property name.
///		Every identifier is accepted, the empty GUID included: an identifier no exercise has is the handler's not-found result, not a validation failure.
/// </summary>
public sealed class UpdateExerciseCommandValidator
	: AbstractValidator<UpdateExerciseCommand>
{
	/// <summary>
	///		Initializes a new instance of <see cref="UpdateExerciseCommandValidator"/> with one policy rule for the owner and for each of the four fields.
	/// </summary>
	public UpdateExerciseCommandValidator()
	{
		RuleFor(command =>
			command.OwnerSubject)
			.SatisfiesPolicy(ExercisePolicy.ValidateOwnerSubject);

		RuleFor(command =>
			command.Name)
			.SatisfiesPolicy(ExercisePolicy.ValidateName);

		RuleFor(command =>
			command.PrimaryMuscles)
			.SatisfiesPolicy(ExercisePolicy.ValidatePrimaryMuscles);

		RuleFor(command =>
			command.SecondaryMuscles)
			.SatisfiesPolicy(ExercisePolicy.ValidateSecondaryMuscles);

		RuleFor(command =>
			command.Instructions)
			.SatisfiesPolicy(ExercisePolicy.ValidateInstructions);
	}
}
