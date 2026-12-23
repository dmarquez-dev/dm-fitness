using DMFitness.Application.Features.Exercises.Commands.CreateExercise;

namespace DMFitness.Tests.Unit.Application.Features.Exercises.Commands.CreateExercise;

public class CreateExerciseCommandValidatorTests
{
	private const string Owner = "6f1c2d3e-4b5a-4c7d-8e9f-0a1b2c3d4e5f";

	private readonly CreateExerciseCommandValidator _validator;

	public CreateExerciseCommandValidatorTests()
	{
		_validator = new CreateExerciseCommandValidator();
	}

	[Fact]
	public void Validate_WithEveryFieldValid_ReturnsNoFailures()
	{
		// Arrange
		var command = ToCommand(ExerciseInput.Valid);

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().BeEmpty();
	}

	[Fact]
	public void Validate_WithOnlyOwnerAndNameAndEveryListNull_ReturnsNoFailures()
	{
		// Arrange
		var command = ToCommand(ExerciseInput.NameOnly);

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().BeEmpty();
	}

	[Fact]
	public void Validate_WithSameMuscleInBothLists_ReturnsNoFailures()
	{
		// Arrange
		var command = ToCommand(
			ExerciseInput.Valid with
			{
				PrimaryMuscles = ["glutes"],
				SecondaryMuscles = ["glutes"]
			});

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().BeEmpty();
	}

	[Theory]
	[MemberData(
		nameof(ExerciseInput.InvalidCases),
		MemberType = typeof(ExerciseInput))]
	public void Validate_WithOneFieldBreakingARule_ReturnsOneFailureUnderThatFieldsContractKey(
		string invalidCase,
		string expectedKey)
	{
		// Arrange
		var command = ToCommand(ExerciseInput.Invalid(invalidCase));

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().ContainSingle();
		ExerciseInput.ContractKey(result.Errors[0].PropertyName).Should().Be(expectedKey);
		result.Errors[0].ErrorMessage.Should().StartWith(expectedKey);
	}

	[Fact]
	public void Validate_WithAllFourFieldsInvalid_ReturnsExactlyOneFailureForEachOfTheFour()
	{
		// Arrange
		var command = ToCommand(ExerciseInput.AllFourInvalid);

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().HaveCount(4);
		result.Errors
			.Select(failure =>
				failure.PropertyName)
			.Should()
			.BeEquivalentTo(
				[
					nameof(CreateExerciseCommand.Name),
					nameof(CreateExerciseCommand.PrimaryMuscles),
					nameof(CreateExerciseCommand.SecondaryMuscles),
					nameof(CreateExerciseCommand.Instructions)
				]);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void Validate_WithBlankOwnerSubject_ReturnsOneFailureUnderOwnerSubject(string ownerSubject)
	{
		// Arrange
		var command = ToCommand(ExerciseInput.Valid) with { OwnerSubject = ownerSubject };

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().ContainSingle(failure =>
			failure.PropertyName == nameof(CreateExerciseCommand.OwnerSubject));
	}

	private static CreateExerciseCommand ToCommand(ExerciseInput input) =>
		new(
			Owner,
			input.Name,
			input.PrimaryMuscles,
			input.SecondaryMuscles,
			input.Instructions);
}
