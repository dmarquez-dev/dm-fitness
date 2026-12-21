using System.Collections;
using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace DMFitness.Tests.Integration.Common;

/// <summary>
///		Records every log entry a host writes, so a test can inspect them.
/// </summary>
public sealed class LogRecorder
	: ILoggerProvider
{
	private readonly ConcurrentQueue<LogEntry> _entries = new();

	/// <summary>
	///		Gets the entries recorded since the start or the last <see cref="Clear"/>, in order.
	/// </summary>
	public IReadOnlyList<LogEntry> Entries =>
		[.. _entries];

	/// <summary>
	///		Forgets the entries recorded so far.
	/// </summary>
	public void Clear() =>
		_entries.Clear();

	/// <summary>
	///		Creates the logger of a category.
	/// </summary>
	/// <param name="categoryName">
	///		The category.
	/// </param>
	/// <returns>
	///		A logger that writes to this recorder.
	/// </returns>
	public ILogger CreateLogger(string categoryName) =>
		new RecordingLogger(
			categoryName,
			_entries);

	/// <summary>
	///		Does nothing: the recorded entries stay readable after the host is disposed.
	/// </summary>
	public void Dispose()
	{
	}

	private sealed class RecordingLogger(
		string category,
		ConcurrentQueue<LogEntry> entries)
			: ILogger
	{
		public IDisposable? BeginScope<TState>(TState state)
			where TState : notnull =>
				null;

		public bool IsEnabled(LogLevel logLevel) =>
			logLevel != LogLevel.None;

		public void Log<TState>(
			LogLevel logLevel,
			EventId eventId,
			TState state,
			Exception? exception,
			Func<TState, Exception?, string> formatter)
		{
			var values = new Dictionary<string, string>();

			if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
			{
				foreach (var pair in pairs)
				{
					values[pair.Key] = Render(pair.Value);
				}
			}

			entries.Enqueue(
				new LogEntry(
					category,
					logLevel,
					formatter(
						state,
						exception),
					values,
					exception));
		}

		private static string Render(object? value) =>
			value switch
			{
				null => string.Empty,
				string text => text,
				IEnumerable items => string.Join(
					", ",
					items
						.Cast<object?>()
						.Select(Render)),
				_ => value.ToString() ?? string.Empty
			};
	}
}
