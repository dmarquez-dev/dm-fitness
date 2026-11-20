using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Common.Results;

namespace DMFitness.Tests.Unit.Application;

public sealed class RejectedTestCommandHandler(
	HandlerInvocationLog log)
		: ICommandHandler<RejectedTestCommand, int>
{
	public Task<Result<int>> HandleAsync(
		RejectedTestCommand command,
		CancellationToken cancellationToken)
	{
		log.Record(nameof(RejectedTestCommandHandler));

		return Task.FromResult(Result<int>.Success(1));
	}
}
