using Microsoft.Extensions.Logging;

namespace DMFitness.Tests.Integration.Common;

/// <summary>
///		One log entry the host wrote.
/// </summary>
/// <param name="Category">
///		The log category.
/// </param>
/// <param name="Level">
///		The log level.
/// </param>
/// <param name="Message">
///		The formatted message.
/// </param>
/// <param name="Values">
///		The structured values by name, each as text.
/// </param>
/// <param name="Exception">
///		The logged exception, or null when there is none.
/// </param>
public sealed record LogEntry(
	string Category,
	LogLevel Level,
	string Message,
	IReadOnlyDictionary<string, string> Values,
	Exception? Exception)
{
	/// <summary>
	///		Gets everything the entry says, in one text: its message, its structured values and its exception with every inner exception.
	/// </summary>
	public string Text =>
		string.Join(
			Environment.NewLine,
			[
				Message,
				.. Values.Select(value =>
					$"{value.Key}={value.Value}"),
				Exception?.ToString() ?? string.Empty
			]);
}
