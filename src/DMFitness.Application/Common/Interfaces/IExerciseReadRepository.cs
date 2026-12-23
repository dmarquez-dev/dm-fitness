using DMFitness.Application.Features.Exercises.DTOs;

namespace DMFitness.Application.Common.Interfaces;

/// <summary>
///		Reads the exercises one caller can see: the catalog and the caller's own custom exercises, never another user's.
///		Database failures propagate as exceptions and are never translated into an empty result.
/// </summary>
public interface IExerciseReadRepository
{
	/// <summary>
	///		Returns one page of the exercises the caller can see that match the source and every non-null criterion.
	///		It never returns null; when nothing matches, the page has no items and a total count of zero.
	/// </summary>
	/// <param name="criteria">
	///		The caller's owner subject, the source, the normalised filters and paging, with a page of at least 1 and a page size from 1 to 100.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task<ExercisePageDto> ListAsync(
		ExerciseListCriteria criteria,
		CancellationToken cancellationToken);

	/// <summary>
	///		Returns the catalog exercise or the caller's own custom exercise with the given identifier, or null when the caller can see none with it.
	///		Another user's custom exercise is null, exactly like an unknown identifier, and it never throws for either.
	/// </summary>
	/// <param name="id">
	///		The identifier of the exercise.
	/// </param>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the caller.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task<ExerciseDto?> GetByIdAsync(
		Guid id,
		string ownerSubject,
		CancellationToken cancellationToken);
}
