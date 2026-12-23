using DMFitness.Domain.Exceptions;
using DMFitness.Domain.Policies;

namespace DMFitness.Domain.Entities.Exercise;

/// <summary>
///		Represents one exercise, either of the shared exercise catalog or a custom exercise one user owns.
///		Catalog exercises are seeded once and never change; a custom exercise is created and edited through its domain methods.
///		An exercise is custom exactly when <see cref="OwnerSubject"/> is not null.
/// </summary>
public sealed partial class Exercise
	: AuditableEntity
{
	/// <summary>
	///		Initializes a new catalog exercise and stores every value as given, without trimming or case folding.
	///		It leaves <see cref="OwnerSubject"/> null and applies none of the rules of <see cref="ExercisePolicy"/>, because the catalog data is accepted as published.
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

	// Assigns the fields a catalog exercise and a custom exercise share, applying no rule.
	// CreateCustom calls it after validating, and it is the constructor EF Core binds when it
	// materializes a row, so a custom row's null SourceId never reaches the catalog constructor's checks.
	private Exercise(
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
		Name = name;
		Force = force;
		Level = level;
		Mechanic = mechanic;
		Equipment = equipment;
		PrimaryMuscles = primaryMuscles;
		SecondaryMuscles = secondaryMuscles;
		Instructions = instructions;
		Category = category;
	}

	/// <summary>
	///		Gets the slug that identifies a catalog exercise in the free-exercise-db data set, for example "3_4_Sit-Up", or null for a custom exercise.
	///		It is unique across the catalog.
	/// </summary>
	public string? SourceId { get; private set; }

	/// <summary>
	///		Gets the DM Auth subject identifier ("sub") of the user who owns a custom exercise, or null for a catalog exercise.
	///		An exercise is custom exactly when it is not null.
	/// </summary>
	public string? OwnerSubject { get; private set; }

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
