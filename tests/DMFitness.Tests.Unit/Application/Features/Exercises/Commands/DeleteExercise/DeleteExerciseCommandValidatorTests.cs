using DMFitness.Application.Features.Exercises.Commands.DeleteExercise;

namespace DMFitness.Tests.Unit.Application.Features.Exercises.Commands.DeleteExercise;

public class DeleteExerciseCommandValidatorTests
{
	private const string Owner = "6f1c2d3e-4b5a-4c7d-8e9f-0a1b2c3d4e5f";

	private readonly DeleteExerciseCommandValidator _validator;

	public DeleteExerciseCommandValidatorTests()
	{
		_validator = new DeleteExerciseCommandValidator();
	}

	[Fact]
	public void Validate_WithIdAndOwner_ReturnsNoFailures()
	{
		// Arrange
		var command = new DeleteExerciseCommand(
			new Guid("3a5c7e9b-2d4f-4b6a-8c1e-9f0a2b4c6d8e"),
			Owner);

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().BeEmpty();
	}

	[Fact]
	public void Validate_WithEmptyId_ReturnsNoFailures()
	{
		// Arrange
		var command = new DeleteExerciseCommand(
			Guid.Empty,
			Owner);

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().BeEmpty();
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void Validate_WithBlankOwnerSubject_ReturnsOneFailureUnderOwnerSubject(string ownerSubject)
	{
		// Arrange
		var command = new DeleteExerciseCommand(
			Guid.Empty,
			ownerSubject);

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().ContainSingle(failure =>
			failure.PropertyName == nameof(DeleteExerciseCommand.OwnerSubject));
	}
}
