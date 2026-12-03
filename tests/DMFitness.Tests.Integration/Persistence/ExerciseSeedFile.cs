using System.Text.Json;
using DMFitness.Infrastructure.Persistence;
using DMFitness.Infrastructure.Persistence.Seed;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Reads the seed file embedded in the Infrastructure assembly, independently of the seeder, so tests compute their expected values from the catalog itself.
///		Every key is read by name and a missing key throws, so the reader cannot mistake an absent value for a null one.
/// </summary>
public static class ExerciseSeedFile
{
	private static readonly Lazy<IReadOnlyList<ExerciseFields>> LazyRecords = new(ReadRecords);

	/// <summary>
	///		Gets every seed record, in the file's order.
	/// </summary>
	public static IReadOnlyList<ExerciseFields> Records =>
		LazyRecords.Value;

	private static IReadOnlyList<ExerciseFields> ReadRecords()
	{
		using var stream = typeof(FitnessDbContext).Assembly.GetManifestResourceStream(ExerciseSeeder.ResourceName)
			?? throw new InvalidOperationException($"The embedded seed resource '{ExerciseSeeder.ResourceName}' was not found.");

		using var document = JsonDocument.Parse(stream);

		return
		[
			.. document.RootElement
				.EnumerateArray()
				.Select(record =>
					new ExerciseFields(
						RequiredString(
							record,
							"id"),
						RequiredString(
							record,
							"name"),
						record.GetProperty("force").GetString(),
						RequiredString(
							record,
							"level"),
						record.GetProperty("mechanic").GetString(),
						record.GetProperty("equipment").GetString(),
						Strings(
							record,
							"primaryMuscles"),
						Strings(
							record,
							"secondaryMuscles"),
						Strings(
							record,
							"instructions"),
						RequiredString(
							record,
							"category")))
		];
	}

	private static string RequiredString(
		JsonElement record,
		string key) =>
			record.GetProperty(key).GetString()
				?? throw new InvalidOperationException($"The seed record key '{key}' is null.");

	private static IReadOnlyList<string> Strings(
		JsonElement record,
		string key) =>
			[
				.. record
					.GetProperty(key)
					.EnumerateArray()
					.Select(element =>
						element.GetString()
							?? throw new InvalidOperationException($"The seed record key '{key}' holds a null."))
			];
}
