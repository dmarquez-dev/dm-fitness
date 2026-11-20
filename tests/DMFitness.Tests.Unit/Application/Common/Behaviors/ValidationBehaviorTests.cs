using DMFitness.Application.Common.Behaviors;
using DMFitness.Application.Common.Results;
using FluentValidation;
using FluentValidation.Results;

namespace DMFitness.Tests.Unit.Application.Common.Behaviors;

public class ValidationBehaviorTests
{
	private readonly IValidator<TestCommand> _firstValidator;
	private readonly IValidator<TestCommand> _secondValidator;
	private readonly TestCommand _command;
	private readonly Result<int> _handlerResult;
	private int _nextCalls;

	public ValidationBehaviorTests()
	{
		_firstValidator = Substitute.For<IValidator<TestCommand>>();
		_secondValidator = Substitute.For<IValidator<TestCommand>>();
		_command = new TestCommand("Squat");
		_handlerResult = Result<int>.Success(7);
	}

	[Fact]
	public async Task HandleAsync_WhenEveryValidatorPasses_InvokesNextOnceAndReturnsItsResult()
	{
		// Arrange
		SetUpValidator(
			_firstValidator,
			[]);

		SetUpValidator(
			_secondValidator,
			[]);

		var behavior = new ValidationBehavior<TestCommand, int>([_firstValidator, _secondValidator]);

		// Act
		var result = await behavior.HandleAsync(
			_command,
			Next,
			CancellationToken.None);

		// Assert
		_nextCalls.Should().Be(1);
		result.Should().BeSameAs(_handlerResult);
	}

	[Fact]
	public async Task HandleAsync_WhenValidatorsFail_ReturnsEveryFailureInOrderWithoutInvokingNext()
	{
		// Arrange
		SetUpValidator(
			_firstValidator,
			[
				new ValidationFailure(
					"Name",
					"Name is required."),
				new ValidationFailure(
					"Sets",
					"Sets must be positive.")
			]);

		SetUpValidator(
			_secondValidator,
			[
				new ValidationFailure(
					"Reps",
					"Reps must be positive.")
			]);

		var behavior = new ValidationBehavior<TestCommand, int>([_firstValidator, _secondValidator]);

		// Act
		var result = await behavior.HandleAsync(
			_command,
			Next,
			CancellationToken.None);

		// Assert
		_nextCalls.Should().Be(0);
		result.IsSuccess.Should().BeFalse();
		result.Errors.Should().Equal(
			new Error(
				"Name",
				"Name is required.",
				ErrorType.Validation),
			new Error(
				"Sets",
				"Sets must be positive.",
				ErrorType.Validation),
			new Error(
				"Reps",
				"Reps must be positive.",
				ErrorType.Validation));
	}

	[Fact]
	public async Task HandleAsync_WithNoValidators_InvokesNextOnceAndReturnsItsResult()
	{
		// Arrange
		var behavior = new ValidationBehavior<TestCommand, int>([]);

		// Act
		var result = await behavior.HandleAsync(
			_command,
			Next,
			CancellationToken.None);

		// Assert
		_nextCalls.Should().Be(1);
		result.Should().BeSameAs(_handlerResult);
	}

	private Task<Result<int>> Next()
	{
		_nextCalls++;

		return Task.FromResult(_handlerResult);
	}

	private void SetUpValidator(
		IValidator<TestCommand> validator,
		List<ValidationFailure> failures)
	{
		validator
			.ValidateAsync(
				_command,
				Arg.Any<CancellationToken>())
			.Returns(new ValidationResult(failures));
	}
}
