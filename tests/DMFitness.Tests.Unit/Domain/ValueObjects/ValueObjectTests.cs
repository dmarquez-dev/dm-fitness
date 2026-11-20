namespace DMFitness.Tests.Unit.Domain.ValueObjects;

public class ValueObjectTests
{
	[Fact]
	public void Equals_WithEqualValues_ReturnsTrueAndSharesHashCode()
	{
		// Arrange
		var first = new TestQuantity(
			5,
			"kg");

		var second = new TestQuantity(
			5,
			"kg");

		// Act
		var equalByMethod = first.Equals(second);
		var equalByOperator = first == second;

		// Assert
		equalByMethod.Should().BeTrue();
		equalByOperator.Should().BeTrue();
		first.GetHashCode().Should().Be(second.GetHashCode());
	}

	[Fact]
	public void Equals_WithDifferentValues_ReturnsFalse()
	{
		// Arrange
		var first = new TestQuantity(
			5,
			"kg");

		var second = new TestQuantity(
			6,
			"kg");

		// Act
		var equalByMethod = first.Equals(second);
		var equalByOperator = first == second;

		// Assert
		equalByMethod.Should().BeFalse();
		equalByOperator.Should().BeFalse();
	}
}
