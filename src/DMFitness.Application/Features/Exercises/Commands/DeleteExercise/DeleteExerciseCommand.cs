using DMFitness.Application.Common.Messaging;

namespace DMFitness.Application.Features.Exercises.Commands.DeleteExercise;

/// <summary>
///		Deletes one of the caller's custom exercises for good.
///		On success the result carries the identifier of the deleted exercise.
/// </summary>
/// <param name="Id">
///		The identifier of the exercise to delete.
/// </param>
/// <param name="OwnerSubject">
///		The DM Auth subject identifier ("sub") of the caller, who must own the exercise.
/// </param>
public record DeleteExerciseCommand(
	Guid Id,
	string OwnerSubject)
		: ICommand<Guid>;
