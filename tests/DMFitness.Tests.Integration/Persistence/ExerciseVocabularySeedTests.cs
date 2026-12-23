using DMFitness.Domain.Policies;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Covers that the muscle vocabulary of <see cref="ExerciseVocabulary"/>, the only vocabulary an exercise has, holds exactly the distinct muscles the embedded seed file uses, ignoring order.
///		The seed file is read through <see cref="ExerciseSeedFile"/>, independently of the seeder.
/// </summary>
public class ExerciseVocabularySeedTests
{
	[Fact]
	public void Muscles_ComparedWithTheSeedFile_HoldsExactlyThePrimaryAndSecondaryMusclesItUses()
	{
		// Arrange
		var seedValues = ExerciseSeedFile.Records
			.SelectMany(record =>
				record.PrimaryMuscles.Concat(record.SecondaryMuscles))
			.Distinct(StringComparer.Ordinal)
			.ToList();

		// Act
		var vocabulary = ExerciseVocabulary.Muscles;

		// Assert
		vocabulary.Should().OnlyHaveUniqueItems();
		vocabulary.Should().BeEquivalentTo(seedValues);
	}
}
