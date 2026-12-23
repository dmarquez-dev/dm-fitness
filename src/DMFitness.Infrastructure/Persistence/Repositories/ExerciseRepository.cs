using DMFitness.Application.Common.Interfaces;
using DMFitness.Domain.Entities.Exercise;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Infrastructure.Persistence.Repositories;

/// <summary>
///		Reads and writes one owner's custom exercises in SQL Server through the request's database context.
/// </summary>
/// <param name="dbContext">
///		The database context that tracks and saves the exercises.
/// </param>
internal sealed class ExerciseRepository(
	FitnessDbContext dbContext)
		: IExerciseRepository
{
	/// <summary>
	///		Returns the tracked custom exercise with the given id that the owner owns, or null when the owner owns none with it.
	/// </summary>
	/// <param name="id">
	///		The exercise's identifier.
	/// </param>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the owner.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The tracked exercise, or null.
	/// </returns>
	public Task<Exercise?> GetOwnedAsync(
		Guid id,
		string ownerSubject,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(ownerSubject);

		return dbContext.Exercises
			.Where(exercise =>
				exercise.Id == id
				&& exercise.OwnerSubject == ownerSubject)
			.FirstOrDefaultAsync(cancellationToken);
	}

	/// <summary>
	///		Returns whether the owner owns a custom exercise named <paramref name="name"/>, leaving out the exercise with <paramref name="excludedId"/> when one is given.
	///		The name is compared in SQL against the Name column, whose collation ignores letter case and keeps accents.
	/// </summary>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the owner.
	/// </param>
	/// <param name="name">
	///		The trimmed name to look for.
	/// </param>
	/// <param name="excludedId">
	///		The identifier of an exercise to leave out, or null.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		True when such an exercise exists.
	/// </returns>
	public Task<bool> OwnerHasNameAsync(
		string ownerSubject,
		string name,
		Guid? excludedId,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(ownerSubject);
		ArgumentNullException.ThrowIfNull(name);

		var query = dbContext.Exercises
			.AsNoTracking()
			.Where(exercise =>
				exercise.OwnerSubject == ownerSubject
				&& exercise.Name == name);

		if (excludedId is { } id)
		{
			query = query.Where(exercise =>
				exercise.Id != id);
		}

		return query.AnyAsync(cancellationToken);
	}

	/// <summary>
	///		Starts tracking the exercise as added; EF Core generates its sequential identifier here.
	/// </summary>
	/// <param name="exercise">
	///		The exercise to add.
	/// </param>
	public void Add(Exercise exercise)
	{
		ArgumentNullException.ThrowIfNull(exercise);

		dbContext.Exercises.Add(exercise);
	}

	/// <summary>
	///		Marks the exercise as deleted.
	/// </summary>
	/// <param name="exercise">
	///		The exercise to remove.
	/// </param>
	public void Remove(Exercise exercise)
	{
		ArgumentNullException.ThrowIfNull(exercise);

		dbContext.Exercises.Remove(exercise);
	}

	/// <summary>
	///		Saves every pending change of the database context.
	/// </summary>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public Task SaveChangesAsync(CancellationToken cancellationToken) =>
		dbContext.SaveChangesAsync(cancellationToken);
}
