using DMFitness.Domain.Entities.Exercise;

namespace DMFitness.Application.Common.Interfaces;

/// <summary>
///		Reads and writes the custom exercises of one owner for the exercise commands.
///		Changes are written only by <see cref="SaveChangesAsync"/>, and database failures propagate as exceptions.
/// </summary>
public interface IExerciseRepository
{
	/// <summary>
	///		Returns the custom exercise with the given identifier that the owner owns, tracked so that changes to it are saved, or null when the owner owns none with it.
	///		A catalog exercise and another user's custom exercise are null, exactly like an unknown identifier.
	/// </summary>
	/// <param name="id">
	///		The identifier of the exercise.
	/// </param>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the owner.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task<Exercise?> GetOwnedAsync(
		Guid id,
		string ownerSubject,
		CancellationToken cancellationToken);

	/// <summary>
	///		Returns whether the owner owns a custom exercise whose name equals the given name under the database's name comparison, which ignores letter case.
	///		The exercise with <paramref name="excludedId"/>, when one is given, is left out of the check.
	/// </summary>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the owner.
	/// </param>
	/// <param name="name">
	///		The trimmed name to look for.
	/// </param>
	/// <param name="excludedId">
	///		The identifier of an exercise to leave out of the check, or null to check every exercise of the owner.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task<bool> OwnerHasNameAsync(
		string ownerSubject,
		string name,
		Guid? excludedId,
		CancellationToken cancellationToken);

	/// <summary>
	///		Starts tracking a new exercise so that the next save inserts it.
	/// </summary>
	/// <param name="exercise">
	///		The exercise to add.
	/// </param>
	void Add(Exercise exercise);

	/// <summary>
	///		Marks a tracked exercise for deletion so that the next save deletes it.
	/// </summary>
	/// <param name="exercise">
	///		The exercise to remove.
	/// </param>
	void Remove(Exercise exercise);

	/// <summary>
	///		Writes every pending addition, change and removal to the database.
	/// </summary>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task SaveChangesAsync(CancellationToken cancellationToken);
}
