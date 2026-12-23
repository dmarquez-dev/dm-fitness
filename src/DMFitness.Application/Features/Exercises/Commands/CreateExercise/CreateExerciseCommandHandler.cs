using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Common.Results;
using DMFitness.Application.Features.Exercises.DTOs;
using DMFitness.Domain.Entities.Exercise;

namespace DMFitness.Application.Features.Exercises.Commands.CreateExercise;

/// <summary>
///		Handles the <see cref="CreateExerciseCommand"/> by creating a custom exercise owned by the caller.
/// </summary>
/// <param name="exerciseRepository">
///		The repository that reads and writes custom exercises.
/// </param>
public sealed class CreateExerciseCommandHandler(
	IExerciseRepository exerciseRepository)
		: ICommandHandler<CreateExerciseCommand, ExerciseDto>
{
	/// <summary>
	///		Handles the <see cref="CreateExerciseCommand"/> by creating the exercise and saving it once, returning its detail with the trimmed name.
	///		Returns <see cref="ExerciseErrors.NameConflict"/>, adding and saving nothing, when the caller already owns a custom exercise with the trimmed name, ignoring letter case.
	/// </summary>
	/// <param name="command">
	///		The validated command carrying the owner and the exercise's fields.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public async Task<Result<ExerciseDto>> HandleAsync(
		CreateExerciseCommand command,
		CancellationToken cancellationToken)
	{
		// The validator has rejected a null name, level or category before this handler runs.
		var name = command.Name!.Trim();

		var nameTaken = await exerciseRepository.OwnerHasNameAsync(
			command.OwnerSubject,
			name,
			null,
			cancellationToken);

		if (nameTaken)
		{
			return Result<ExerciseDto>.Failure(ExerciseErrors.NameConflict);
		}

		var exercise = Exercise.CreateCustom(
			command.OwnerSubject,
			name,
			command.Force,
			command.Level!,
			command.Mechanic,
			command.Equipment,
			command.PrimaryMuscles.ToStoredList(),
			command.SecondaryMuscles.ToStoredList(),
			command.Instructions.ToStoredList(),
			command.Category!);

		exerciseRepository.Add(exercise);

		await exerciseRepository.SaveChangesAsync(cancellationToken);

		return Result<ExerciseDto>.Success(exercise.ToDto());
	}
}
