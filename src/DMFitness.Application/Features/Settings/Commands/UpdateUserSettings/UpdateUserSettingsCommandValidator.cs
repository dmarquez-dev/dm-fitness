using DMFitness.Application.Features.Exercises.Commands;
using DMFitness.Domain.Policies;
using FluentValidation;

namespace DMFitness.Application.Features.Settings.Commands.UpdateUserSettings;

/// <summary>
///		Validates an <see cref="UpdateUserSettingsCommand"/> with the rules of <see cref="UserSettingsPolicy"/>, reporting every failing field under its property name.
/// </summary>
public sealed class UpdateUserSettingsCommandValidator
	: AbstractValidator<UpdateUserSettingsCommand>
{
	/// <summary>
	///		Initializes a new instance of <see cref="UpdateUserSettingsCommandValidator"/> with one policy rule for the owner and one for the weight unit.
	/// </summary>
	public UpdateUserSettingsCommandValidator()
	{
		RuleFor(command =>
			command.OwnerSubject)
			.SatisfiesPolicy(UserSettingsPolicy.ValidateOwnerSubject);

		RuleFor(command =>
			command.WeightUnit)
			.SatisfiesPolicy(UserSettingsPolicy.ValidateWeightUnit);
	}
}
