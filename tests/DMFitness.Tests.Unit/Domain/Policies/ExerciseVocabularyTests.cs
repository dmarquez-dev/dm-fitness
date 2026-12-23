using DMFitness.Domain.Policies;

namespace DMFitness.Tests.Unit.Domain.Policies;

public class ExerciseVocabularyTests
{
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
	public void Muscles_WhenCastToMutableCollection_CannotBeChanged()
	{
		// Arrange
		var muscles = (ICollection<string>)ExerciseVocabulary.Muscles;

		// Act
		var exception = Record.Exception(() =>
			muscles.Add("wings"));

		// Assert
		exception.Should().BeOfType<NotSupportedException>();
		ExerciseVocabulary.Muscles.Should().HaveCount(17);
	}
}
