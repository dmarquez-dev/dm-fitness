using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Exercises.DTOs;

namespace DMFitness.Application.Features.Exercises.Queries.GetExercise;

/// <summary>
///		Requests one exercise the caller can see, a catalog exercise or one of the caller's own custom exercises, by its identifier.
///		The result is null when no such exercise has the identifier, including when another user's custom exercise has it.
/// </summary>
/// <param name="Id">
///		The identifier of the exercise.
/// </param>
/// <param name="OwnerSubject">
///		The DM Auth subject identifier ("sub") of the caller.
/// </param>
public record GetExerciseQuery(
	Guid Id,
	string OwnerSubject)
		: IQuery<ExerciseDto?>;
