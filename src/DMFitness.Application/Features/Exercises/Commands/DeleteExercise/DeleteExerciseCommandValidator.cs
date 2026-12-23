using DMFitness.Domain.Policies;
using FluentValidation;

namespace DMFitness.Application.Features.Exercises.Commands.DeleteExercise;

/// <summary>
///		Validates a <see cref="DeleteExerciseCommand"/>'s owner with <see cref="ExercisePolicy"/>.
///		Every identifier is accepted, the empty GUID included: an identifier no exercise has is the handler's not-found result, not a validation failure.
/// </summary>
public sealed class DeleteExerciseCommandValidator
	: AbstractValidator<DeleteExerciseCommand>
{
	/// <summary>
	///		Initializes a new instance of <see cref="DeleteExerciseCommandValidator"/> with the owner's policy rule.
	/// </summary>
	public DeleteExerciseCommandValidator()
	{
		RuleFor(command =>
			command.OwnerSubject)
			.SatisfiesPolicy(ExercisePolicy.ValidateOwnerSubject);
	}
}
