using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Results;
using DMFitness.Application.Features.Exercises;
using DMFitness.Application.Features.Exercises.Commands.UpdateExercise;
using DMFitness.Domain.Entities.Exercise;

namespace DMFitness.Tests.Unit.Application.Features.Exercises.Commands.UpdateExercise;

public class UpdateExerciseCommandHandlerTests
{
	private const string Owner = "6f1c2d3e-4b5a-4c7d-8e9f-0a1b2c3d4e5f";

	private const string TrimmedName = "Banded Hip Thrust";

	private static readonly Guid Id = new("3a5c7e9b-2d4f-4b6a-8c1e-9f0a2b4c6d8e");

	private readonly IExerciseRepository _repository;
	private readonly UpdateExerciseCommandHandler _handler;

	public UpdateExerciseCommandHandlerTests()
	{
		_repository = Substitute.For<IExerciseRepository>();

		_handler = new UpdateExerciseCommandHandler(_repository);
	}

	[Fact]
	public async Task HandleAsync_WhenCallerOwnsNoExerciseWithTheId_ReturnsNotFoundAndSavesNothing()
	{
		// Arrange
		var command = ToCommand(ExerciseInput.Valid);

		_repository
			.GetOwnedAsync(
				Arg.Any<Guid>(),
				Arg.Any<string>(),
				Arg.Any<CancellationToken>())
			.Returns((Exercise?)null);

		// Act
		var result = await _handler.HandleAsync(
			command,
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

		await _repository
			.DidNotReceive()
			.SaveChangesAsync(Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task HandleAsync_WhenAnotherOwnedExerciseHasTheName_ReturnsConflictAndSavesNothing()
	{
		// Arrange
		var exercise = OwnedExercise();
		var command = ToCommand(ExerciseInput.Valid);

		_repository
			.GetOwnedAsync(
				Id,
				Owner,
				Arg.Any<CancellationToken>())
			.Returns(exercise);

		_repository
			.OwnerHasNameAsync(
				Owner,
				TrimmedName,
				Arg.Is<Guid?>(excludedId =>
					excludedId == Id),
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
		exercise.Name.Should().Be("Old Name");

		await _repository
			.DidNotReceive()
			.SaveChangesAsync(Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task HandleAsync_WhenOnlyTheExerciseItselfHasTheName_ExcludesItsIdAndReturnsSuccess()
	{
		// Arrange
		var exercise = OwnedExercise();
		var command = ToCommand(ExerciseInput.Valid with { Name = "BANDED hip thrust" });

		_repository
			.GetOwnedAsync(
				Id,
				Owner,
				Arg.Any<CancellationToken>())
			.Returns(exercise);

		// Without the exclusion, the exercise's own name matches.
		_repository
			.OwnerHasNameAsync(
				Owner,
				"BANDED hip thrust",
				Arg.Is<Guid?>(excludedId =>
					excludedId != Id),
				Arg.Any<CancellationToken>())
			.Returns(true);

		_repository
			.OwnerHasNameAsync(
				Owner,
				"BANDED hip thrust",
				Arg.Is<Guid?>(excludedId =>
					excludedId == Id),
				Arg.Any<CancellationToken>())
			.Returns(false);

		// Act
		var result = await _handler.HandleAsync(
			command,
			CancellationToken.None);

		// Assert
		result.IsSuccess.Should().BeTrue();
		result.Value!.Name.Should().Be("BANDED hip thrust");
	}

	[Fact]
	public async Task HandleAsync_WithValidCommand_ReturnsUpdatedExerciseAfterOneSave()
	{
		// Arrange
		var exercise = OwnedExercise();
		var command = ToCommand(ExerciseInput.Valid);

		_repository
			.GetOwnedAsync(
				Id,
				Owner,
				Arg.Any<CancellationToken>())
			.Returns(exercise);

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
		exercise.UpdatedAt.Should().NotBeNull();

		await _repository
			.Received(1)
			.SaveChangesAsync(Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task HandleAsync_WithAbsentOptionalFields_ClearsThemOnTheExercise()
	{
		// Arrange
		var exercise = Exercise.CreateCustom(
			Owner,
			"Old Name",
			"pull",
			"expert",
			"isolation",
			"cable",
			["lats"],
			["biceps"],
			["Pull."],
			"strength");

		var command = ToCommand(ExerciseInput.RequiredOnly);

		_repository
			.GetOwnedAsync(
				Id,
				Owner,
				Arg.Any<CancellationToken>())
			.Returns(exercise);

		// Act
		var result = await _handler.HandleAsync(
			command,
			CancellationToken.None);

		// Assert
		result.IsSuccess.Should().BeTrue();
		exercise.Force.Should().BeNull();
		exercise.Mechanic.Should().BeNull();
		exercise.Equipment.Should().BeNull();
		exercise.PrimaryMuscles.Should().BeEmpty();
		exercise.SecondaryMuscles.Should().BeEmpty();
		exercise.Instructions.Should().BeEmpty();
	}

	private static Exercise OwnedExercise() =>
		Exercise.CreateCustom(
			Owner,
			"Old Name",
			null,
			"expert",
			null,
			null,
			[],
			[],
			[],
			"stretching");

	private static UpdateExerciseCommand ToCommand(ExerciseInput input) =>
		new(
			Id,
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
