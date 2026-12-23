using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Exercises.DTOs;

namespace DMFitness.Application.Features.Exercises.Commands.UpdateExercise;

/// <summary>
///		Replaces every field of one of the caller's custom exercises.
///		Every field member carries the value as the HTTP request supplied it, null when absent, and <see cref="UpdateExerciseCommandValidator"/> checks it before the handler runs.
///		An absent list clears the stored list.
/// </summary>
/// <param name="Id">
///		The identifier of the exercise to update.
/// </param>
/// <param name="OwnerSubject">
///		The DM Auth subject identifier ("sub") of the caller, who must own the exercise.
/// </param>
/// <param name="Name">
///		The new display name; required, and stored trimmed.
/// </param>
/// <param name="PrimaryMuscles">
///		The new muscles the exercise mainly works, or null for none.
/// </param>
/// <param name="SecondaryMuscles">
///		The new muscles the exercise also works, or null for none.
/// </param>
/// <param name="Instructions">
///		The new steps for performing the exercise, in order, or null for none.
/// </param>
public record UpdateExerciseCommand(
	Guid Id,
	string OwnerSubject,
	string? Name,
	IReadOnlyList<string?>? PrimaryMuscles,
	IReadOnlyList<string?>? SecondaryMuscles,
	IReadOnlyList<string?>? Instructions)
		: ICommand<ExerciseDto>;
