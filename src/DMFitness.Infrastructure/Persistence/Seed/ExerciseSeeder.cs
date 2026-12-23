using System.Text.Json;
using DMFitness.Domain.Entities.Exercise;
using DMFitness.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Infrastructure.Persistence.Seed;

/// <summary>
///		Seeds the exercise catalog from the embedded free-exercise-db file.
///		A run inserts an exercise for every seed record whose id is not already a source identifier in the table, and never updates or deletes a row.
///		Custom exercises have no source identifier, so a run neither reads nor touches them.
///		The synchronous and asynchronous entry points share the same logic and differ only in how they query and save.
/// </summary>
internal static class ExerciseSeeder
{
	/// <summary>
	///		The manifest resource name under which the seed file is embedded in this assembly.
	/// </summary>
	public const string ResourceName = "DMFitness.Infrastructure.Persistence.Seed.exercises.json";

	private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

	/// <summary>
	///		Inserts the missing catalog exercises and saves them in one call.
	///		EF Core tools and migration bundles call only this synchronous entry point.
	/// </summary>
	/// <param name="context">
	///		The context to seed through.
	/// </param>
	public static void Seed(DbContext context)
	{
		var records = ReadRecords();

		var existingSourceIds = context
			.Set<Exercise>()
			.AsNoTracking()
			.Where(exercise =>
				exercise.SourceId != null)
			.Select(exercise =>
				exercise.SourceId!)
			.ToHashSet(StringComparer.Ordinal);

		var missing = CreateMissing(
			records,
			existingSourceIds);

		if (missing.Count == 0)
		{
			return;
		}

		context
			.Set<Exercise>()
			.AddRange(missing);

		context.SaveChanges();
	}

	/// <summary>
	///		Inserts the missing catalog exercises and saves them in one call.
	/// </summary>
	/// <param name="context">
	///		The context to seed through.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public static async Task SeedAsync(
		DbContext context,
		CancellationToken cancellationToken)
	{
		var records = ReadRecords();

		var existingSourceIds = await context
			.Set<Exercise>()
			.AsNoTracking()
			.Where(exercise =>
				exercise.SourceId != null)
			.Select(exercise =>
				exercise.SourceId!)
			.ToHashSetAsync(
				StringComparer.Ordinal,
				cancellationToken);

		var missing = CreateMissing(
			records,
			existingSourceIds);

		if (missing.Count == 0)
		{
			return;
		}

		context
			.Set<Exercise>()
			.AddRange(missing);

		await context.SaveChangesAsync(cancellationToken);
	}

	private static IReadOnlyList<ExerciseSeedRecord> ReadRecords()
	{
		// The resource is embedded in this assembly, so reading it is an in-memory operation, not I/O.
		using var stream = typeof(ExerciseSeeder).Assembly.GetManifestResourceStream(ResourceName)
			?? throw new InvalidOperationException($"The embedded seed resource '{ResourceName}' was not found.");

		return JsonSerializer.Deserialize<List<ExerciseSeedRecord>>(
				stream,
				SerializerOptions)
			?? throw new InvalidOperationException($"The embedded seed resource '{ResourceName}' holds no records.");
	}

	private static List<Exercise> CreateMissing(
		IReadOnlyList<ExerciseSeedRecord> records,
		HashSet<string> existingSourceIds)
	{
		var missing = new List<Exercise>();

		foreach (var record in records)
		{
			if (record.Id is not null && existingSourceIds.Contains(record.Id))
			{
				continue;
			}

			missing.Add(CreateExercise(record));
		}

		return missing;
	}

	private static Exercise CreateExercise(ExerciseSeedRecord record)
	{
		try
		{
			// The null-forgiving operators hand external values to the constructor, which rejects every null it does not allow.
			return new Exercise(
				record.Id!,
				record.Name!,
				record.Force,
				record.Level!,
				record.Mechanic,
				record.Equipment,
				record.PrimaryMuscles!,
				record.SecondaryMuscles!,
				record.Instructions!,
				record.Category!);
		}
		catch (DomainException exception)
		{
			throw new InvalidOperationException(
				$"The seed record '{record.Id}' is not a valid exercise: {exception.Message}",
				exception);
		}
	}
}
