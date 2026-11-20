using DMFitness.Application.Common.Messaging;

namespace DMFitness.Tests.Unit.Application;

public record RejectedTestCommand(
	string Name)
		: ICommand<int>;
