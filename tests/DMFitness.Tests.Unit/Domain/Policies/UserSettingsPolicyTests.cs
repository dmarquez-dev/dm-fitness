using DMFitness.Domain.Policies;

namespace DMFitness.Tests.Unit.Domain.Policies;

public class UserSettingsPolicyTests
{
	private const string WeightUnitError = "weightUnit must be kg or lb.";

	// Every value but exactly "kg" or "lb": letter case, a whole word, another unit, surrounding spaces, empty and null.
	// The entity and the command validator tests read the same set.
	public static TheoryData<string?> InvalidWeightUnits =>
		new(
			"KG",
			"Kg",
			"LB",
			"pounds",
			"st",
			"kg ",
			" lb",
			"",
			null);

	public static TheoryData<string?> InvalidOwnerSubjects =>
		new(
			null,
			"",
			"   ",
			new string('a', 256));

	[Theory]
	[InlineData("kg")]
	[InlineData("lb")]
	public void ValidateWeightUnit_WithKgOrLb_ReturnsValid(string weightUnit)
	{
		// Arrange
		// Act
		var result = UserSettingsPolicy.ValidateWeightUnit(weightUnit);

		// Assert
		result.IsValid.Should().BeTrue();
		result.Error.Should().BeNull();
	}

	[Theory]
	[MemberData(nameof(InvalidWeightUnits))]
	public void ValidateWeightUnit_WithAnythingButExactlyKgOrLb_ReturnsInvalidWithTheWeightUnitError(string? weightUnit)
	{
		// Arrange
		// Act
		var result = UserSettingsPolicy.ValidateWeightUnit(weightUnit);

		// Assert
		result.IsValid.Should().BeFalse();
		result.Error.Should().Be(WeightUnitError);
	}

	[Theory]
	[MemberData(nameof(InvalidOwnerSubjects))]
	public void ValidateOwnerSubject_WithBlankOrTooLongSubject_ReturnsInvalidAboutOwnerSubject(string? ownerSubject)
	{
		// Arrange
		// Act
		var result = UserSettingsPolicy.ValidateOwnerSubject(ownerSubject);

		// Assert
		result.IsValid.Should().BeFalse();
		result.Error.Should().StartWith("ownerSubject");
	}

	[Fact]
	public void ValidateOwnerSubject_With255CharacterSubject_ReturnsValid()
	{
		// Arrange
		var ownerSubject = new string('a', 255);

		// Act
		var result = UserSettingsPolicy.ValidateOwnerSubject(ownerSubject);

		// Assert
		result.IsValid.Should().BeTrue();
		result.Error.Should().BeNull();
	}

	[Fact]
	public void OwnerSubjectMaxLength_WhenRead_EqualsTheExerciseOwnerSubjectLimit()
	{
		// Arrange
		// Act
		// Assert
		UserSettingsPolicy.OwnerSubjectMaxLength.Should().Be(ExercisePolicy.OwnerSubjectMaxLength);
	}
}
