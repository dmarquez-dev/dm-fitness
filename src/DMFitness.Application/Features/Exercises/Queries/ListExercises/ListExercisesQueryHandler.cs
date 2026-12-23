using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Exercises.DTOs;

namespace DMFitness.Application.Features.Exercises.Queries.ListExercises;

/// <summary>
///		Handles the <see cref="ListExercisesQuery"/> by normalising its filters and reading the page from <see cref="IExerciseReadRepository"/>.
/// </summary>
/// <param name="exerciseReadRepository">
///		The repository that reads the exercise catalog.
/// </param>
public sealed class ListExercisesQueryHandler(
	IExerciseReadRepository exerciseReadRepository)
		: IQueryHandler<ListExercisesQuery, ExercisePageDto>
{
	/// <summary>
	///		Handles the <see cref="ListExercisesQuery"/> by trimming each string filter, treating an empty or whitespace filter as absent, and returning the repository's page unchanged.
	///		The owner, the source, the page and the page size are passed through unchanged, because the Web layer supplies the owner and enforces the others' values.
	/// </summary>
	/// <param name="query">
	///		The query carrying the filters and paging as the request supplied them.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public Task<ExercisePageDto> HandleAsync(
		ListExercisesQuery query,
		CancellationToken cancellationToken)
	{
		var criteria = new ExerciseListCriteria(
			query.OwnerSubject,
			Normalise(query.Search),
			Normalise(query.Muscle),
			Normalise(query.Equipment),
			Normalise(query.Level),
			Normalise(query.Category),
			query.Source,
			query.Page,
			query.PageSize);

		return exerciseReadRepository.ListAsync(
			criteria,
			cancellationToken);
	}

	private static string? Normalise(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}

		return value.Trim();
	}
}
