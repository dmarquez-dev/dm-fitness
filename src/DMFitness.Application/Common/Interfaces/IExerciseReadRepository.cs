using DMFitness.Application.Features.Exercises.DTOs;

namespace DMFitness.Application.Common.Interfaces;

/// <summary>
///		Reads the exercise catalog.
///		Database failures propagate as exceptions and are never translated into an empty result.
/// </summary>
public interface IExerciseReadRepository
{
	/// <summary>
	///		Returns one page of the exercises that match every non-null criterion.
	///		It never returns null; when nothing matches, the page has no items and a total count of zero.
	/// </summary>
	/// <param name="criteria">
	///		The normalised filters and paging, with a page of at least 1 and a page size from 1 to 100.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task<ExercisePageDto> ListAsync(
		ExerciseListCriteria criteria,
		CancellationToken cancellationToken);

	/// <summary>
	///		Returns the exercise with the given identifier, or null when none has it.
	///		It never throws for an unknown identifier.
	/// </summary>
	/// <param name="id">
	///		The identifier of the exercise.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task<ExerciseDto?> GetByIdAsync(
		Guid id,
		CancellationToken cancellationToken);
}
