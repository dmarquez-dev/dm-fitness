using DMFitness.Domain.Policies;

namespace DMFitness.Tests.Unit.Domain.Policies;

public class PolicyResultTests
{
	[Fact]
	public void Valid_WhenCalled_ReturnsValidResultWithoutError()
	{
		// Arrange
		// Act
		var result = PolicyResult.Valid();

		// Assert
		result.IsValid.Should().BeTrue();
		result.Error.Should().BeNull();
	}

	[Fact]
	public void Invalid_WithError_ReturnsInvalidResultCarryingError()
	{
		// Arrange
		const string error = "name must not be null, empty or whitespace.";

		// Act
		var result = PolicyResult.Invalid(error);

		// Assert
		result.IsValid.Should().BeFalse();
		result.Error.Should().Be(error);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void Invalid_WithBlankError_ThrowsArgumentException(string? error)
	{
		// Arrange
		// Act
		var exception = Record.Exception(() =>
			PolicyResult.Invalid(error!));

		// Assert
		exception.Should().BeAssignableTo<ArgumentException>();
	}
}
