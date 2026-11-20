using DMFitness.Application.Common.Messaging;

namespace DMFitness.Tests.Unit.Application.Common.Messaging;

public record TestQuery(
	string Name)
		: IQuery<string>;
