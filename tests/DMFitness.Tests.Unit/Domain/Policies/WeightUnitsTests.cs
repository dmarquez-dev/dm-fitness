using DMFitness.Domain.Policies;

namespace DMFitness.Tests.Unit.Domain.Policies;

public class WeightUnitsTests
{
	[Fact]
	public void Constants_WhenRead_AreTheLowercaseSymbolsWithKilogramsTheDefault()
	{
		// Arrange
		// Act
		// Assert
		WeightUnits.Kilograms.Should().Be("kg");
		WeightUnits.Pounds.Should().Be("lb");
		WeightUnits.Default.Should().Be(WeightUnits.Kilograms);
	}

	[Fact]
	public void All_WhenRead_HoldsKilogramsThenPounds()
	{
		// Arrange
		// Act
		var units = WeightUnits.All;

		// Assert
		units.Should().Equal("kg", "lb");
	}

	[Fact]
	public void All_WhenCastToMutableCollection_CannotBeChanged()
	{
		// Arrange
		var units = (ICollection<string>)WeightUnits.All;

		// Act
		var exception = Record.Exception(() =>
			units.Add("st"));

		// Assert
		exception.Should().BeOfType<NotSupportedException>();
		WeightUnits.All.Should().HaveCount(2);
	}
}
