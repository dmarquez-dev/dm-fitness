using DMFitness.Application.Common.Messaging;

namespace DMFitness.Tests.Unit.Application.Common.Messaging;

public record UnhandledTestQuery(
	string Name)
		: IQuery<string>;
