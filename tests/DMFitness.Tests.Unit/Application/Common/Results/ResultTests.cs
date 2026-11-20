using DMFitness.Application.Common.Results;

namespace DMFitness.Tests.Unit.Application.Common.Results;

public class ResultTests
{
	[Fact]
	public void Success_WithValue_ReturnsSuccessfulResultWithValueAndNoErrors()
	{
		// Arrange
		const int value = 42;

		// Act
		var result = Result<int>.Success(value);

		// Assert
		result.IsSuccess.Should().BeTrue();
		result.Value.Should().Be(value);
		result.Errors.Should().BeEmpty();
	}

	[Fact]
	public void Failure_WithSingleError_ReturnsFailedResultHoldingExactlyThatError()
	{
		// Arrange
		var error = new Error(
			"Name",
			"Name is required.",
			ErrorType.Validation);

		// Act
		var result = Result<int>.Failure(error);

		// Assert
		result.IsSuccess.Should().BeFalse();
		result.Errors.Should().ContainSingle()
			.Which.Should().Be(error);
	}

	[Fact]
	public void Failure_WithEmptyList_ThrowsArgumentOutOfRangeException()
	{
		// Arrange
		IReadOnlyList<Error> errors = [];

		// Act
		var act = () =>
			Result<int>.Failure(errors);

		// Assert
		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Failure_WithNullList_ThrowsArgumentNullException()
	{
		// Arrange
		IReadOnlyList<Error> errors = null!;

		// Act
		var act = () =>
			Result<int>.Failure(errors);

		// Assert
		act.Should().Throw<ArgumentNullException>();
	}
}
