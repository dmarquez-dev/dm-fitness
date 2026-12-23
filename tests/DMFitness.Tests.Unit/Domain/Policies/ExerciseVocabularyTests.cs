using DMFitness.Domain.Policies;

namespace DMFitness.Tests.Unit.Domain.Policies;

public class ExerciseVocabularyTests
{
	[Fact]
	public void Levels_WhenRead_HoldsTheSeedLevelsInOrder()
	{
		// Arrange
		// Act
		var levels = ExerciseVocabulary.Levels;

		// Assert
		levels.Should().Equal("beginner", "intermediate", "expert");
	}

	[Fact]
	public void Categories_WhenRead_HoldsTheSeedCategoriesInOrder()
	{
		// Arrange
		// Act
		var categories = ExerciseVocabulary.Categories;

		// Assert
		categories.Should().Equal("cardio", "olympic weightlifting", "plyometrics", "powerlifting", "strength", "stretching", "strongman");
	}

	[Fact]
	public void Forces_WhenRead_HoldsTheSeedForcesInOrder()
	{
		// Arrange
		// Act
		var forces = ExerciseVocabulary.Forces;

		// Assert
		forces.Should().Equal("pull", "push", "static");
	}

	[Fact]
	public void Mechanics_WhenRead_HoldsTheSeedMechanicsInOrder()
	{
		// Arrange
		// Act
		var mechanics = ExerciseVocabulary.Mechanics;

		// Assert
		mechanics.Should().Equal("compound", "isolation");
	}

	[Fact]
	public void Equipment_WhenRead_HoldsTheSeedEquipmentInOrder()
	{
		// Arrange
		// Act
		var equipment = ExerciseVocabulary.Equipment;

		// Assert
		equipment.Should().Equal("bands", "barbell", "body only", "cable", "dumbbell", "e-z curl bar", "exercise ball", "foam roll", "kettlebells", "machine", "medicine ball", "other");
	}

	[Fact]
	public void Muscles_WhenRead_HoldsTheSeedMusclesInOrder()
	{
		// Arrange
		// Act
		var muscles = ExerciseVocabulary.Muscles;

		// Assert
		muscles.Should().Equal("abdominals", "abductors", "adductors", "biceps", "calves", "chest", "forearms", "glutes", "hamstrings", "lats", "lower back", "middle back", "neck", "quadriceps", "shoulders", "traps", "triceps");
	}

	[Fact]
	public void Levels_WhenCastToMutableList_CannotBeChanged()
	{
		// Arrange
		var levels = (ICollection<string>)ExerciseVocabulary.Levels;

		// Act
		var exception = Record.Exception(() =>
			levels.Add("master"));

		// Assert
		exception.Should().BeOfType<NotSupportedException>();
		ExerciseVocabulary.Levels.Should().HaveCount(3);
	}
}
