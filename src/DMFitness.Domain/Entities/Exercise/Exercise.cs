using DMFitness.Domain.Exceptions;

namespace DMFitness.Domain.Entities.Exercise;

/// <summary>
///		Represents one exercise of the shared exercise catalog.
///		Catalog rows are seeded once and never change, so the entity has no domain methods.
/// </summary>
public sealed partial class Exercise
	: Entity
{
	/// <summary>
	///		Initializes a new instance of <see cref="Exercise"/> and stores every value as given, without trimming or case folding.
	///		The identifier is left empty for the persistence layer to generate.
	/// </summary>
	/// <param name="sourceId">
	///		The slug that identifies the exercise in the free-exercise-db data set, for example "3_4_Sit-Up".
	/// </param>
	/// <param name="name">
	///		The display name of the exercise.
	/// </param>
	/// <param name="force">
	///		The force the exercise applies, for example "pull", or null when the data set gives none.
	/// </param>
	/// <param name="level">
	///		The difficulty level of the exercise, for example "beginner".
	/// </param>
	/// <param name="mechanic">
	///		The mechanic of the exercise, for example "compound", or null when the data set gives none.
	/// </param>
	/// <param name="equipment">
	///		The equipment the exercise needs, for example "dumbbell", or null when the data set gives none.
	/// </param>
	/// <param name="primaryMuscles">
	///		The muscles the exercise mainly works, in the order the data set lists them.
	/// </param>
	/// <param name="secondaryMuscles">
	///		The muscles the exercise also works, in the order the data set lists them.
	/// </param>
	/// <param name="instructions">
	///		The steps for performing the exercise, in order.
	/// </param>
	/// <param name="category">
	///		The category of the exercise, for example "strength".
	/// </param>
	/// <exception cref="DomainException">
	///		Thrown when <paramref name="sourceId"/>, <paramref name="name"/>, <paramref name="level"/> or <paramref name="category"/> is null, empty or whitespace.
	///		Also thrown when <paramref name="primaryMuscles"/>, <paramref name="secondaryMuscles"/> or <paramref name="instructions"/> is null.
	///		The message names the offending parameter.
	/// </exception>
	public Exercise(
		string sourceId,
		string name,
		string? force,
		string level,
		string? mechanic,
		string? equipment,
		IReadOnlyList<string> primaryMuscles,
		IReadOnlyList<string> secondaryMuscles,
		IReadOnlyList<string> instructions,
		string category)
	{
		RequireText(
			sourceId,
			nameof(sourceId));

		RequireText(
			name,
			nameof(name));

		RequireText(
			level,
			nameof(level));

		RequireText(
			category,
			nameof(category));

		RequireList(
			primaryMuscles,
			nameof(primaryMuscles));

		RequireList(
			secondaryMuscles,
			nameof(secondaryMuscles));

		RequireList(
			instructions,
			nameof(instructions));

		SourceId = sourceId;
		Name = name;
		Force = force;
		Level = level;
		Mechanic = mechanic;
		Equipment = equipment;
		PrimaryMuscles = primaryMuscles;
		SecondaryMuscles = secondaryMuscles;
		Instructions = instructions;
		Category = category;

		static void RequireText(
			string? value,
			string parameterName)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				throw new DomainException($"{parameterName} must not be null, empty or whitespace.");
			}
		}

		static void RequireList(
			IReadOnlyList<string>? value,
			string parameterName)
		{
			if (value is null)
			{
				throw new DomainException($"{parameterName} must not be null.");
			}
		}
	}

	/// <summary>
	///		Gets the slug that identifies the exercise in the free-exercise-db data set, for example "3_4_Sit-Up".
	///		It is unique across the catalog.
	/// </summary>
	public string SourceId { get; private set; }

	/// <summary>
	///		Gets the display name of the exercise.
	/// </summary>
	public string Name { get; private set; }

	/// <summary>
	///		Gets the force the exercise applies, or null when the data set gives none.
	/// </summary>
	public string? Force { get; private set; }

	/// <summary>
	///		Gets the difficulty level of the exercise.
	/// </summary>
	public string Level { get; private set; }

	/// <summary>
	///		Gets the mechanic of the exercise, or null when the data set gives none.
	/// </summary>
	public string? Mechanic { get; private set; }

	/// <summary>
	///		Gets the equipment the exercise needs, or null when the data set gives none.
	/// </summary>
	public string? Equipment { get; private set; }

	/// <summary>
	///		Gets the muscles the exercise mainly works, in the order the data set lists them.
	/// </summary>
	public IReadOnlyList<string> PrimaryMuscles { get; private set; }

	/// <summary>
	///		Gets the muscles the exercise also works, in the order the data set lists them.
	/// </summary>
	public IReadOnlyList<string> SecondaryMuscles { get; private set; }

	/// <summary>
	///		Gets the steps for performing the exercise, in order.
	/// </summary>
	public IReadOnlyList<string> Instructions { get; private set; }

	/// <summary>
	///		Gets the category of the exercise.
	/// </summary>
	public string Category { get; private set; }
}
