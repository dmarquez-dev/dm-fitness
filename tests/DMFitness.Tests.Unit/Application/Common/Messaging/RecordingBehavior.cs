using DMFitness.Application.Common.Messaging;

namespace DMFitness.Tests.Unit.Application.Common.Messaging;

public sealed class RecordingBehavior(
	string name,
	List<string> log)
		: IPipelineBehavior<TestQuery, string>
{
	public async Task<string> HandleAsync(
		TestQuery request,
		Func<Task<string>> next,
		CancellationToken cancellationToken)
	{
		log.Add($"{name}:before");

		var response = await next();

		log.Add($"{name}:after");

		return response;
	}
}
