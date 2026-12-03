using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Exercises.DTOs;

namespace DMFitness.Application.Features.Exercises.Queries.GetExercise;

/// <summary>
///		Handles the <see cref="GetExerciseQuery"/> by reading the exercise from <see cref="IExerciseReadRepository"/>.
/// </summary>
/// <param name="exerciseReadRepository">
///		The repository that reads the exercise catalog.
/// </param>
public sealed class GetExerciseQueryHandler(
	IExerciseReadRepository exerciseReadRepository)
		: IQueryHandler<GetExerciseQuery, ExerciseDto?>
{
	/// <summary>
	///		Handles the <see cref="GetExerciseQuery"/> by returning the repository's exercise unchanged, or null when no exercise has the identifier.
	/// </summary>
	/// <param name="query">
	///		The query identifying the exercise to retrieve.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public Task<ExerciseDto?> HandleAsync(
		GetExerciseQuery query,
		CancellationToken cancellationToken)
	{
		return exerciseReadRepository.GetByIdAsync(
			query.Id,
			cancellationToken);
	}
}
