using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Common.Results;

namespace DMFitness.Application.Features.Exercises.Commands.DeleteExercise;

/// <summary>
///		Handles the <see cref="DeleteExerciseCommand"/> by deleting one of the caller's custom exercises.
/// </summary>
/// <param name="exerciseRepository">
///		The repository that reads and writes custom exercises.
/// </param>
public sealed class DeleteExerciseCommandHandler(
	IExerciseRepository exerciseRepository)
		: ICommandHandler<DeleteExerciseCommand, Guid>
{
	/// <summary>
	///		Handles the <see cref="DeleteExerciseCommand"/> by removing the exercise and saving once, returning its identifier.
	///		Returns <see cref="ExerciseErrors.NotFound"/>, removing and saving nothing, when the caller owns no custom exercise with the identifier.
	/// </summary>
	/// <param name="command">
	///		The validated command carrying the identifier and the owner.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public async Task<Result<Guid>> HandleAsync(
		DeleteExerciseCommand command,
		CancellationToken cancellationToken)
	{
		var exercise = await exerciseRepository.GetOwnedAsync(
			command.Id,
			command.OwnerSubject,
			cancellationToken);

		if (exercise is null)
		{
			return Result<Guid>.Failure(ExerciseErrors.NotFound);
		}

		exerciseRepository.Remove(exercise);

		await exerciseRepository.SaveChangesAsync(cancellationToken);

		return Result<Guid>.Success(command.Id);
	}
}
