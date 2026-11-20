using FluentValidation;

namespace DMFitness.Tests.Unit.Application;

public sealed class RejectedTestCommandValidator
	: AbstractValidator<RejectedTestCommand>
{
	public RejectedTestCommandValidator()
	{
		RuleFor(command => command.Name)
			.Must(_ => false)
			.WithMessage("Name is always rejected.");
	}
}
