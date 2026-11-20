using DMFitness.Domain.Exceptions;

namespace DMFitness.Tests.Unit.Domain.Exceptions;

public class DomainExceptionTests
{
	[Fact]
	public void Constructor_WithMessage_IsCatchableAsExceptionCarryingMessage()
	{
		// Arrange
		const string message = "Amount must not be negative.";
		Exception? caught = null;

		// Act
		try
		{
			throw new DomainException(message);
		}
		catch (Exception exception)
		{
			caught = exception;
		}

		// Assert
		caught.Should().BeOfType<DomainException>();
		caught!.Message.Should().Be(message);
	}
}
