using DMFitness.Application.Features.Settings.Commands.UpdateUserSettings;
using DMFitness.Tests.Unit.Domain.Policies;

namespace DMFitness.Tests.Unit.Application.Features.Settings.Commands.UpdateUserSettings;

public class UpdateUserSettingsCommandValidatorTests
{
	private const string Owner = "6f1c2d3e-4b5a-4c7d-8e9f-0a1b2c3d4e5f";

	private readonly UpdateUserSettingsCommandValidator _validator;

	public UpdateUserSettingsCommandValidatorTests()
	{
		_validator = new UpdateUserSettingsCommandValidator();
	}

	[Theory]
	[InlineData("kg")]
	[InlineData("lb")]
	public void Validate_WithValidSubjectAndKgOrLb_ReturnsNoFailures(string weightUnit)
	{
		// Arrange
		var command = new UpdateUserSettingsCommand(
			Owner,
			weightUnit);

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().BeEmpty();
	}

	[Theory]
	[MemberData(
		nameof(UserSettingsPolicyTests.InvalidWeightUnits),
		MemberType = typeof(UserSettingsPolicyTests))]
	public void Validate_WithInvalidWeightUnit_ReturnsOneFailureUnderWeightUnit(string? weightUnit)
	{
		// Arrange
		var command = new UpdateUserSettingsCommand(
			Owner,
			weightUnit);

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().ContainSingle();
		result.Errors[0].PropertyName.Should().Be(nameof(UpdateUserSettingsCommand.WeightUnit));
		result.Errors[0].ErrorMessage.Should().Be("weightUnit must be kg or lb.");
	}

	[Fact]
	public void Validate_WithEmptyOwnerSubject_ReturnsOneFailureUnderOwnerSubject()
	{
		// Arrange
		var command = new UpdateUserSettingsCommand(
			"",
			"kg");

		// Act
		var result = _validator.Validate(command);

		// Assert
		result.Errors.Should().ContainSingle();
		result.Errors[0].PropertyName.Should().Be(nameof(UpdateUserSettingsCommand.OwnerSubject));
	}
}
