using DMFitness.Domain.Policies;

namespace DMFitness.Tests.Unit.Domain.Policies;

public class ExercisePolicyTests
{
	[Fact]
	public void ValidateOwnerSubject_WithValidInvalidAndNull_ReturnsResultsWithoutThrowing()
	{
		// Arrange
		// Act
		var valid = ExercisePolicy.ValidateOwnerSubject("owner-subject");
		var invalid = ExercisePolicy.ValidateOwnerSubject(new string('a', 256));
		var nullValue = ExercisePolicy.ValidateOwnerSubject(null);

		// Assert
		AssertValid(valid);
		AssertInvalid(
			invalid,
			"ownerSubject");
		AssertInvalid(
			nullValue,
			"ownerSubject");
	}

	[Fact]
	public void ValidateName_WithValidInvalidAndNull_ReturnsResultsWithoutThrowing()
	{
		// Arrange
		// Act
		var valid = ExercisePolicy.ValidateName("Cable Fly");
		var invalid = ExercisePolicy.ValidateName(new string('a', 101));
		var nullValue = ExercisePolicy.ValidateName(null);

		// Assert
		AssertValid(valid);
		AssertInvalid(
			invalid,
			"name");
		AssertInvalid(
			nullValue,
			"name");
	}

	[Fact]
	public void ValidatePrimaryMuscles_WithValidInvalidAndNull_ReturnsResultsWithoutThrowing()
	{
		// Arrange
		// Act
		var valid = ExercisePolicy.ValidatePrimaryMuscles(["lats", "middle back"]);
		var invalid = ExercisePolicy.ValidatePrimaryMuscles(["lats", null]);
		var nullValue = ExercisePolicy.ValidatePrimaryMuscles(null);

		// Assert
		AssertValid(valid);
		AssertInvalid(
			invalid,
			"primaryMuscles");
		AssertValid(nullValue);
	}

	[Fact]
	public void ValidateSecondaryMuscles_WithValidInvalidAndNull_ReturnsResultsWithoutThrowing()
	{
		// Arrange
		// Act
		var valid = ExercisePolicy.ValidateSecondaryMuscles(["neck"]);
		var invalid = ExercisePolicy.ValidateSecondaryMuscles(["neck", "neck"]);
		var nullValue = ExercisePolicy.ValidateSecondaryMuscles(null);

		// Assert
		AssertValid(valid);
		AssertInvalid(
			invalid,
			"secondaryMuscles");
		AssertValid(nullValue);
	}

	[Fact]
	public void ValidateInstructions_WithValidInvalidAndNull_ReturnsResultsWithoutThrowing()
	{
		// Arrange
		// Act
		var valid = ExercisePolicy.ValidateInstructions(["Step one.", "Step two."]);
		var invalid = ExercisePolicy.ValidateInstructions(["Step one.", null]);
		var nullValue = ExercisePolicy.ValidateInstructions(null);

		// Assert
		AssertValid(valid);
		AssertInvalid(
			invalid,
			"instructions");
		AssertValid(nullValue);
	}

	[Fact]
	public void Constants_WhenRead_MatchTheDeclaredLimits()
	{
		// Arrange
		// Act
		// Assert
		ExercisePolicy.NameMaxLength.Should().Be(100);
		ExercisePolicy.OwnerSubjectMaxLength.Should().Be(255);
		ExercisePolicy.InstructionsMaxCount.Should().Be(30);
		ExercisePolicy.InstructionMaxLength.Should().Be(1000);
	}

	private static void AssertValid(PolicyResult result)
	{
		result.IsValid.Should().BeTrue();
		result.Error.Should().BeNull();
	}

	private static void AssertInvalid(
		PolicyResult result,
		string fieldName)
	{
		result.IsValid.Should().BeFalse();
		result.Error.Should().StartWith($"{fieldName} ");
	}
}
