using DMFitness.Domain.Entities;
using DMFitness.Domain.Exceptions;
using ExerciseEntity = DMFitness.Domain.Entities.Exercise.Exercise;

namespace DMFitness.Tests.Unit.Domain.Entities.Exercise;

public class ExerciseTests
{
	[Fact]
	public void Constructor_WithValidArgumentsAndNullOptionals_StoresEveryValueAsGiven()
	{
		// Arrange
		IReadOnlyList<string> primaryMuscles = ["abdominals", "hip flexors"];
		IReadOnlyList<string> secondaryMuscles = ["obliques", "lower back", "quadriceps"];
		IReadOnlyList<string> instructions = ["Lie on your back.", "Raise your torso.", "Lower slowly."];

		// Act
		var exercise = new ExerciseEntity(
			"3_4_Sit-Up",
			"3/4 Sit-Up",
			null,
			"beginner",
			null,
			null,
			primaryMuscles,
			secondaryMuscles,
			instructions,
			"strength");

		// Assert
		exercise.Id.Should().Be(Guid.Empty);
		exercise.SourceId.Should().Be("3_4_Sit-Up");
		exercise.Name.Should().Be("3/4 Sit-Up");
		exercise.Force.Should().BeNull();
		exercise.Level.Should().Be("beginner");
		exercise.Mechanic.Should().BeNull();
		exercise.Equipment.Should().BeNull();
		exercise.PrimaryMuscles.Should().Equal("abdominals", "hip flexors");
		exercise.SecondaryMuscles.Should().Equal("obliques", "lower back", "quadriceps");
		exercise.Instructions.Should().Equal("Lie on your back.", "Raise your torso.", "Lower slowly.");
		exercise.Category.Should().Be("strength");
	}

	[Fact]
	public void Constructor_WithEveryOptionalSupplied_StoresOptionalsAsGiven()
	{
		// Arrange
		IReadOnlyList<string> primaryMuscles = ["biceps"];

		// Act
		var exercise = new ExerciseEntity(
			"Dumbbell_Bicep_Curl",
			"Dumbbell Bicep Curl",
			"pull",
			"beginner",
			"isolation",
			"dumbbell",
			primaryMuscles,
			[],
			[],
			"strength");

		// Assert
		exercise.Force.Should().Be("pull");
		exercise.Mechanic.Should().Be("isolation");
		exercise.Equipment.Should().Be("dumbbell");
	}

	[Fact]
	public void Constructor_WithValidArguments_CreatesCatalogExerciseWithoutOwner()
	{
		// Arrange
		// Act
		var exercise = new ExerciseEntity(
			"3_4_Sit-Up",
			"3/4 Sit-Up",
			null,
			"beginner",
			null,
			null,
			["abdominals"],
			[],
			["Lie on your back."],
			"strength");

		// Assert
		exercise.OwnerSubject.Should().BeNull();
		exercise.Should().BeAssignableTo<AuditableEntity>();
		exercise.UpdatedAt.Should().BeNull();
	}

	[Fact]
	public void Constructor_WithBlankInstructionStep_StoresItWithoutApplyingExercisePolicy()
	{
		// Arrange
		IReadOnlyList<string> instructions = ["Lie on your back.", "", "Lower slowly."];

		// Act
		var exercise = new ExerciseEntity(
			"3_4_Sit-Up",
			"3/4 Sit-Up",
			null,
			"beginner",
			null,
			null,
			["abdominals"],
			[],
			instructions,
			"strength");

		// Assert
		exercise.Instructions.Should().Equal("Lie on your back.", "", "Lower slowly.");
	}

	[Theory]
	[InlineData("sourceId", null)]
	[InlineData("sourceId", "")]
	[InlineData("sourceId", "   ")]
	[InlineData("name", null)]
	[InlineData("name", "")]
	[InlineData("name", "   ")]
	[InlineData("level", null)]
	[InlineData("level", "")]
	[InlineData("level", "   ")]
	[InlineData("category", null)]
	[InlineData("category", "")]
	[InlineData("category", "   ")]
	public void Constructor_WithBlankRequiredString_ThrowsDomainExceptionNamingParameter(
		string parameterName,
		string? value)
	{
		// Arrange
		var expectedMessage = $"{parameterName} must not be null, empty or whitespace.";

		// Act
		var exception = Record.Exception(() =>
			CreateWithString(
				parameterName,
				value));

		// Assert
		exception.Should().BeOfType<DomainException>()
			.Which.Message.Should().Be(expectedMessage);
	}

	[Theory]
	[InlineData("primaryMuscles")]
	[InlineData("secondaryMuscles")]
	[InlineData("instructions")]
	public void Constructor_WithNullList_ThrowsDomainExceptionNamingParameter(string parameterName)
	{
		// Arrange
		var expectedMessage = $"{parameterName} must not be null.";

		// Act
		var exception = Record.Exception(() =>
			CreateWithNullList(parameterName));

		// Assert
		exception.Should().BeOfType<DomainException>()
			.Which.Message.Should().Be(expectedMessage);
	}

	private static ExerciseEntity CreateWithString(
		string parameterName,
		string? value)
	{
		return new ExerciseEntity(
			parameterName == "sourceId" ? value! : "3_4_Sit-Up",
			parameterName == "name" ? value! : "3/4 Sit-Up",
			null,
			parameterName == "level" ? value! : "beginner",
			null,
			null,
			["abdominals"],
			[],
			["Lie on your back."],
			parameterName == "category" ? value! : "strength");
	}

	private static ExerciseEntity CreateWithNullList(string parameterName)
	{
		IReadOnlyList<string> list = ["abdominals"];

		return new ExerciseEntity(
			"3_4_Sit-Up",
			"3/4 Sit-Up",
			null,
			"beginner",
			null,
			null,
			parameterName == "primaryMuscles" ? null! : list,
			parameterName == "secondaryMuscles" ? null! : list,
			parameterName == "instructions" ? null! : list,
			"strength");
	}
}
