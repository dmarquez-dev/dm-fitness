using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Common.Results;
using DMFitness.Application.Features.Exercises.DTOs;

namespace DMFitness.Application.Features.Exercises.Commands.UpdateExercise;

/// <summary>
///		Handles the <see cref="UpdateExerciseCommand"/> by replacing the fields of one of the caller's custom exercises.
/// </summary>
/// <param name="exerciseRepository">
///		The repository that reads and writes custom exercises.
/// </param>
public sealed class UpdateExerciseCommandHandler(
	IExerciseRepository exerciseRepository)
		: ICommandHandler<UpdateExerciseCommand, ExerciseDto>
{
	/// <summary>
	///		Handles the <see cref="UpdateExerciseCommand"/> by replacing the exercise's fields and saving once, returning its updated detail.
	///		Returns <see cref="ExerciseErrors.NotFound"/> when the caller owns no custom exercise with the identifier, and <see cref="ExerciseErrors.NameConflict"/> when another of the caller's custom exercises has the trimmed name, ignoring letter case; neither saves anything.
	///		The exercise's own name never conflicts, so keeping it or changing only its letter case is accepted.
	/// </summary>
	/// <param name="command">
	///		The validated command carrying the identifier, the owner and the exercise's new fields.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public async Task<Result<ExerciseDto>> HandleAsync(
		UpdateExerciseCommand command,
		CancellationToken cancellationToken)
	{
		var exercise = await exerciseRepository.GetOwnedAsync(
			command.Id,
			command.OwnerSubject,
			cancellationToken);

		if (exercise is null)
		{
			return Result<ExerciseDto>.Failure(ExerciseErrors.NotFound);
		}

		// The validator has rejected a null name, level or category before this handler runs.
		var name = command.Name!.Trim();

		var nameTaken = await exerciseRepository.OwnerHasNameAsync(
			command.OwnerSubject,
			name,
			command.Id,
			cancellationToken);

		if (nameTaken)
		{
			return Result<ExerciseDto>.Failure(ExerciseErrors.NameConflict);
		}

		exercise.Update(
			name,
			command.Force,
			command.Level!,
			command.Mechanic,
			command.Equipment,
			command.PrimaryMuscles.ToStoredList(),
			command.SecondaryMuscles.ToStoredList(),
			command.Instructions.ToStoredList(),
			command.Category!);

		await exerciseRepository.SaveChangesAsync(cancellationToken);

		return Result<ExerciseDto>.Success(exercise.ToDto());
	}
}
