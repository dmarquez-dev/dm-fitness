using DMFitness.Domain.Policies;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Covers that each vocabulary of <see cref="ExerciseVocabulary"/> holds exactly the distinct values the embedded seed file uses for its field, ignoring order and null.
///		The seed file is read through <see cref="ExerciseSeedFile"/>, independently of the seeder.
/// </summary>
public class ExerciseVocabularySeedTests
{
	[Fact]
	public void Levels_ComparedWithTheSeedFile_HoldsExactlyTheLevelsItUses()
	{
		// Arrange
		var seedValues = Distinct(ExerciseSeedFile.Records
			.Select(record =>
				record.Level));

		// Act
		var vocabulary = ExerciseVocabulary.Levels;

		// Assert
		vocabulary.Should().OnlyHaveUniqueItems();
		vocabulary.Should().BeEquivalentTo(seedValues);
	}

	[Fact]
	public void Categories_ComparedWithTheSeedFile_HoldsExactlyTheCategoriesItUses()
	{
		// Arrange
		var seedValues = Distinct(ExerciseSeedFile.Records
			.Select(record =>
				record.Category));

		// Act
		var vocabulary = ExerciseVocabulary.Categories;

		// Assert
		vocabulary.Should().OnlyHaveUniqueItems();
		vocabulary.Should().BeEquivalentTo(seedValues);
	}

	[Fact]
	public void Forces_ComparedWithTheSeedFile_HoldsExactlyTheNonNullForcesItUses()
	{
		// Arrange
		var seedValues = Distinct(ExerciseSeedFile.Records
			.Select(record =>
				record.Force));

		// Act
		var vocabulary = ExerciseVocabulary.Forces;

		// Assert
		vocabulary.Should().OnlyHaveUniqueItems();
		vocabulary.Should().BeEquivalentTo(seedValues);
	}

	[Fact]
	public void Mechanics_ComparedWithTheSeedFile_HoldsExactlyTheNonNullMechanicsItUses()
	{
		// Arrange
		var seedValues = Distinct(ExerciseSeedFile.Records
			.Select(record =>
				record.Mechanic));

		// Act
		var vocabulary = ExerciseVocabulary.Mechanics;

		// Assert
		vocabulary.Should().OnlyHaveUniqueItems();
		vocabulary.Should().BeEquivalentTo(seedValues);
	}

	[Fact]
	public void Equipment_ComparedWithTheSeedFile_HoldsExactlyTheNonNullEquipmentItUses()
	{
		// Arrange
		var seedValues = Distinct(ExerciseSeedFile.Records
			.Select(record =>
				record.Equipment));

		// Act
		var vocabulary = ExerciseVocabulary.Equipment;

		// Assert
		vocabulary.Should().OnlyHaveUniqueItems();
		vocabulary.Should().BeEquivalentTo(seedValues);
	}

	[Fact]
	public void Muscles_ComparedWithTheSeedFile_HoldsExactlyThePrimaryAndSecondaryMusclesItUses()
	{
		// Arrange
		var seedValues = Distinct(ExerciseSeedFile.Records
			.SelectMany(record =>
				record.PrimaryMuscles.Concat(record.SecondaryMuscles)));

		// Act
		var vocabulary = ExerciseVocabulary.Muscles;

		// Assert
		vocabulary.Should().OnlyHaveUniqueItems();
		vocabulary.Should().BeEquivalentTo(seedValues);
	}

	private static List<string> Distinct(IEnumerable<string?> values) =>
		[
			.. values
				.OfType<string>()
				.Distinct(StringComparer.Ordinal)
		];
}
