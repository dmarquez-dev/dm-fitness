namespace DMFitness.Tests.Unit.Application;

public sealed class HandlerInvocationLog
{
	private readonly List<string> _entries = [];

	public IReadOnlyList<string> Entries => _entries;

	public void Record(string handlerName)
	{
		_entries.Add(handlerName);
	}
}
