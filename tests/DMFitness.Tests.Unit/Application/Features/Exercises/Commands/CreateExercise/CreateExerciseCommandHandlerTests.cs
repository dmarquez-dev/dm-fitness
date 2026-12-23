using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Results;
using DMFitness.Application.Features.Exercises;
using DMFitness.Application.Features.Exercises.Commands.CreateExercise;
using DMFitness.Domain.Entities.Exercise;

namespace DMFitness.Tests.Unit.Application.Features.Exercises.Commands.CreateExercise;

public class CreateExerciseCommandHandlerTests
{
	private const string Owner = "6f1c2d3e-4b5a-4c7d-8e9f-0a1b2c3d4e5f";

	private const string TrimmedName = "Banded Hip Thrust";

	private readonly IExerciseRepository _repository;
	private readonly CreateExerciseCommandHandler _handler;

	public CreateExerciseCommandHandlerTests()
	{
		_repository = Substitute.For<IExerciseRepository>();

		_handler = new CreateExerciseCommandHandler(_repository);
	}

	[Fact]
	public async Task HandleAsync_WithNameTheOwnerDoesNotHave_ReturnsCustomExerciseWithTrimmedNameAfterOneAddAndOneSave()
	{
		// Arrange
		var command = ToCommand(ExerciseInput.Valid);

		_repository
			.OwnerHasNameAsync(
				Arg.Any<string>(),
				Arg.Any<string>(),
				Arg.Any<Guid?>(),
				Arg.Any<CancellationToken>())
			.Returns(false);

		// Act
		var result = await _handler.HandleAsync(
			command,
			CancellationToken.None);

		// Assert
		result.IsSuccess.Should().BeTrue();
		result.Value!.IsCustom.Should().BeTrue();
		result.Value.Name.Should().Be(TrimmedName);
		result.Value.Force.Should().Be("push");
		result.Value.Level.Should().Be("beginner");
		result.Value.Mechanic.Should().Be("compound");
		result.Value.Equipment.Should().Be("bands");
		result.Value.PrimaryMuscles.Should().Equal("glutes");
		result.Value.SecondaryMuscles.Should().Equal("hamstrings");
		result.Value.Instructions.Should().Equal("Lie back on a bench.", "Drive your hips up.");
		result.Value.Category.Should().Be("strength");

		_repository
			.Received(1)
			.Add(Arg.Is<Exercise>(exercise =>
				exercise.OwnerSubject == Owner
				&& exercise.Name == TrimmedName));

		await _repository
			.Received(1)
			.SaveChangesAsync(Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task HandleAsync_WithPaddedName_ChecksTheOwnersTrimmedNameWithNoExcludedId()
	{
		// Arrange
		var command = ToCommand(ExerciseInput.Valid);

		// Act
		await _handler.HandleAsync(
			command,
			CancellationToken.None);

		// Assert
		await _repository
			.Received(1)
			.OwnerHasNameAsync(
				Owner,
				TrimmedName,
				Arg.Is<Guid?>(excludedId =>
					excludedId == null),
				Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task HandleAsync_WhenOwnerAlreadyHasTheTrimmedName_ReturnsConflictAndAddsAndSavesNothing()
	{
		// Arrange
		var command = ToCommand(ExerciseInput.Valid);

		_repository
			.OwnerHasNameAsync(
				Owner,
				TrimmedName,
				Arg.Is<Guid?>(excludedId =>
					excludedId == null),
				Arg.Any<CancellationToken>())
			.Returns(true);

		// Act
		var result = await _handler.HandleAsync(
			command,
			CancellationToken.None);

		// Assert
		result.IsSuccess.Should().BeFalse();
		result.Errors.Should().ContainSingle(error =>
			error.Type == ErrorType.Conflict);
		result.Errors[0].Should().Be(ExerciseErrors.NameConflict);

		_repository
			.DidNotReceive()
			.Add(Arg.Any<Exercise>());

		await _repository
			.DidNotReceive()
			.SaveChangesAsync(Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task HandleAsync_WithAbsentOptionalFields_ReturnsNullValuesAndEmptyLists()
	{
		// Arrange
		var command = ToCommand(ExerciseInput.RequiredOnly);

		// Act
		var result = await _handler.HandleAsync(
			command,
			CancellationToken.None);

		// Assert
		result.IsSuccess.Should().BeTrue();
		result.Value!.Force.Should().BeNull();
		result.Value.Mechanic.Should().BeNull();
		result.Value.Equipment.Should().BeNull();
		result.Value.PrimaryMuscles.Should().BeEmpty();
		result.Value.SecondaryMuscles.Should().BeEmpty();
		result.Value.Instructions.Should().BeEmpty();
	}

	private static CreateExerciseCommand ToCommand(ExerciseInput input) =>
		new(
			Owner,
			input.Name,
			input.Force,
			input.Level,
			input.Mechanic,
			input.Equipment,
			input.PrimaryMuscles,
			input.SecondaryMuscles,
			input.Instructions,
			input.Category);
}
