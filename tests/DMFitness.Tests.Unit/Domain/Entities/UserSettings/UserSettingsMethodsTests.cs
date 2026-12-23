using DMFitness.Domain.Exceptions;
using DMFitness.Tests.Unit.Domain.Policies;
using UserSettingsEntity = DMFitness.Domain.Entities.UserSettings.UserSettings;

namespace DMFitness.Tests.Unit.Domain.Entities.UserSettings;

public class UserSettingsMethodsTests
{
	private const string Owner = "a1b2c3d4-owner-subject";

	[Theory]
	[InlineData("kg")]
	[InlineData("lb")]
	public void Create_WithValidSubjectAndUnit_ReturnsSettingsHoldingThemWithEmptyIdAndNoUpdateTime(string weightUnit)
	{
		// Arrange
		// Act
		var settings = UserSettingsEntity.Create(
			Owner,
			weightUnit);

		// Assert
		settings.OwnerSubject.Should().Be(Owner);
		settings.WeightUnit.Should().Be(weightUnit);
		settings.Id.Should().BeEmpty();
		settings.UpdatedAt.Should().BeNull();
	}

	[Theory]
	[MemberData(
		nameof(UserSettingsPolicyTests.InvalidWeightUnits),
		MemberType = typeof(UserSettingsPolicyTests))]
	public void Create_WithInvalidWeightUnit_ThrowsDomainExceptionAboutWeightUnit(string? weightUnit)
	{
		// Arrange
		// Act
		var act = () =>
			UserSettingsEntity.Create(
				Owner,
				weightUnit!);

		// Assert
		act.Should()
			.Throw<DomainException>()
			.Which.Message.Should().StartWith("weightUnit");
	}

	[Theory]
	[MemberData(
		nameof(UserSettingsPolicyTests.InvalidOwnerSubjects),
		MemberType = typeof(UserSettingsPolicyTests))]
	public void Create_WithInvalidOwnerSubject_ThrowsDomainExceptionAboutOwnerSubject(string? ownerSubject)
	{
		// Arrange
		// Act
		var act = () =>
			UserSettingsEntity.Create(
				ownerSubject!,
				"kg");

		// Assert
		act.Should()
			.Throw<DomainException>()
			.Which.Message.Should().StartWith("ownerSubject");
	}

	[Fact]
	public void ChangeWeightUnit_WithAnotherUnit_StoresItAndRecordsTheUpdateTime()
	{
		// Arrange
		var settings = UserSettingsEntity.Create(
			Owner,
			"kg");

		// Act
		settings.ChangeWeightUnit("lb");

		// Assert
		settings.WeightUnit.Should().Be("lb");
		settings.UpdatedAt.Should().NotBeNull();
	}

	[Fact]
	public void ChangeWeightUnit_WithTheCurrentUnit_LeavesTheUpdateTimeNull()
	{
		// Arrange
		var settings = UserSettingsEntity.Create(
			Owner,
			"kg");

		// Act
		settings.ChangeWeightUnit("kg");

		// Assert
		settings.UpdatedAt.Should().BeNull();
	}

	[Theory]
	[MemberData(
		nameof(UserSettingsPolicyTests.InvalidWeightUnits),
		MemberType = typeof(UserSettingsPolicyTests))]
	public void ChangeWeightUnit_WithInvalidUnit_ThrowsDomainExceptionAboutWeightUnitAndChangesNothing(string? weightUnit)
	{
		// Arrange
		var settings = UserSettingsEntity.Create(
			Owner,
			"lb");

		// Act
		var act = () =>
			settings.ChangeWeightUnit(weightUnit!);

		// Assert
		act.Should()
			.Throw<DomainException>()
			.Which.Message.Should().StartWith("weightUnit");
		settings.WeightUnit.Should().Be("lb");
		settings.UpdatedAt.Should().BeNull();
	}
}
