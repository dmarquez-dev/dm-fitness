using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Results;
using DMFitness.Application.Features.Exercises;
using DMFitness.Application.Features.Exercises.Commands.DeleteExercise;
using DMFitness.Domain.Entities.Exercise;

namespace DMFitness.Tests.Unit.Application.Features.Exercises.Commands.DeleteExercise;

public class DeleteExerciseCommandHandlerTests
{
	private const string Owner = "6f1c2d3e-4b5a-4c7d-8e9f-0a1b2c3d4e5f";

	private static readonly Guid Id = new("3a5c7e9b-2d4f-4b6a-8c1e-9f0a2b4c6d8e");

	private readonly IExerciseRepository _repository;
	private readonly DeleteExerciseCommandHandler _handler;

	public DeleteExerciseCommandHandlerTests()
	{
		_repository = Substitute.For<IExerciseRepository>();

		_handler = new DeleteExerciseCommandHandler(_repository);
	}

	[Fact]
	public async Task HandleAsync_WhenCallerOwnsNoExerciseWithTheId_ReturnsNotFoundAndRemovesNothing()
	{
		// Arrange
		_repository
			.GetOwnedAsync(
				Arg.Any<Guid>(),
				Arg.Any<string>(),
				Arg.Any<CancellationToken>())
			.Returns((Exercise?)null);

		// Act
		var result = await _handler.HandleAsync(
			new DeleteExerciseCommand(
				Id,
				Owner),
			CancellationToken.None);

		// Assert
		result.IsSuccess.Should().BeFalse();
		result.Errors.Should().ContainSingle(error =>
			error.Type == ErrorType.NotFound);
		result.Errors[0].Should().Be(ExerciseErrors.NotFound);

		await _repository
			.Received(1)
			.GetOwnedAsync(
				Id,
				Owner,
				Arg.Any<CancellationToken>());

		_repository
			.DidNotReceive()
			.Remove(Arg.Any<Exercise>());

		await _repository
			.DidNotReceive()
			.SaveChangesAsync(Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task HandleAsync_WhenCallerOwnsTheExercise_RemovesItSavesOnceAndReturnsItsId()
	{
		// Arrange
		var exercise = Exercise.CreateCustom(
			Owner,
			"Banded Hip Thrust",
			null,
			"beginner",
			null,
			null,
			[],
			[],
			[],
			"strength");

		_repository
			.GetOwnedAsync(
				Id,
				Owner,
				Arg.Any<CancellationToken>())
			.Returns(exercise);

		// Act
		var result = await _handler.HandleAsync(
			new DeleteExerciseCommand(
				Id,
				Owner),
			CancellationToken.None);

		// Assert
		result.IsSuccess.Should().BeTrue();
		result.Value.Should().Be(Id);

		_repository
			.Received(1)
			.Remove(exercise);

		await _repository
			.Received(1)
			.SaveChangesAsync(Arg.Any<CancellationToken>());
	}
}
