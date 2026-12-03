using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Exercises.DTOs;

namespace DMFitness.Application.Features.Exercises.Queries.GetExercise;

/// <summary>
///		Requests one exercise of the catalog by its identifier.
///		The result is null when no exercise has the identifier.
/// </summary>
/// <param name="Id">
///		The identifier of the exercise.
/// </param>
public record GetExerciseQuery(
	Guid Id)
		: IQuery<ExerciseDto?>;
