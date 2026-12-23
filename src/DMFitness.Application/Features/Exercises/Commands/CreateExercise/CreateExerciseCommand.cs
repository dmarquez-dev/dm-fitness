using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Exercises.DTOs;

namespace DMFitness.Application.Features.Exercises.Commands.CreateExercise;

/// <summary>
///		Creates a custom exercise owned by the caller.
///		Every field member carries the value as the HTTP request supplied it, null when absent, and <see cref="CreateExerciseCommandValidator"/> checks it before the handler runs.
/// </summary>
/// <param name="OwnerSubject">
///		The DM Auth subject identifier ("sub") of the caller, who owns the new exercise.
/// </param>
/// <param name="Name">
///		The display name; required, and stored trimmed.
/// </param>
/// <param name="Force">
///		The force the exercise applies, or null when none applies.
/// </param>
/// <param name="Level">
///		The difficulty level; required.
/// </param>
/// <param name="Mechanic">
///		The mechanic of the exercise, or null when none applies.
/// </param>
/// <param name="Equipment">
///		The equipment the exercise needs, or null when none applies.
/// </param>
/// <param name="PrimaryMuscles">
///		The muscles the exercise mainly works, or null for none.
/// </param>
/// <param name="SecondaryMuscles">
///		The muscles the exercise also works, or null for none.
/// </param>
/// <param name="Instructions">
///		The steps for performing the exercise, in order, or null for none.
/// </param>
/// <param name="Category">
///		The category; required.
/// </param>
public record CreateExerciseCommand(
	string OwnerSubject,
	string? Name,
	string? Force,
	string? Level,
	string? Mechanic,
	string? Equipment,
	IReadOnlyList<string?>? PrimaryMuscles,
	IReadOnlyList<string?>? SecondaryMuscles,
	IReadOnlyList<string?>? Instructions,
	string? Category)
		: ICommand<ExerciseDto>;
