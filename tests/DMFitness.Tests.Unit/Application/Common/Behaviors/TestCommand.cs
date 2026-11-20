using DMFitness.Application.Common.Messaging;

namespace DMFitness.Tests.Unit.Application.Common.Behaviors;

public record TestCommand(
	string Name)
		: ICommand<int>;
