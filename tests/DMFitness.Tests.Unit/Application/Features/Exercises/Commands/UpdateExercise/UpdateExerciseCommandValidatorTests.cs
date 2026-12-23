using DMFitness.Application.Features.Exercises.Commands.UpdateExercise;

namespace DMFitness.Tests.Unit.Application.Features.Exercises.Commands.UpdateExercise;

public class UpdateExerciseCommandValidatorTests
{
	private const string Owner = "6f1c2d3e-4b5a-4c7d-8e9f-0a1b2c3d4e5f";

	private static readonly Guid Id = new("3a5c7e9b-2d4f-4b6a-8c1e-9f0a2b4c6d8e");

	private readonly UpdateExerciseCommandValidator _validator;

	public UpdateExerciseCommandValidatorTests()
	{
		_validator = new UpdateExerciseCommandValidator();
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
	public void Validate_WithOnlyNameLevelAndCategory_ReturnsNoFailures()
	{
		// Arrange
		var command = ToCommand(ExerciseInput.RequiredOnly);

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().BeEmpty();
	}

	[Fact]
	public void Validate_WithEmptyId_ReturnsNoFailures()
	{
		// Arrange
		var command = ToCommand(ExerciseInput.Valid) with { Id = Guid.Empty };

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
	public void Validate_WithAllNineFieldsInvalid_ReturnsAFailureForEachOfTheNine()
	{
		// Arrange
		var command = ToCommand(ExerciseInput.AllNineInvalid);

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors
			.Select(failure =>
				ExerciseInput.ContractKey(failure.PropertyName))
			.Should()
			.BeEquivalentTo(ExerciseInput.FieldKeys);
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
			failure.PropertyName == nameof(UpdateExerciseCommand.OwnerSubject));
	}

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
