using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Common.Results;
using FluentValidation;

namespace DMFitness.Application.Common.Behaviors;

/// <summary>
///		Runs every validator registered for a command before its handler.
///		It returns every validation failure as a failed result and invokes the handler only when there are none.
/// </summary>
/// <typeparam name="TCommand">
///		The type of the command validated.
/// </typeparam>
/// <typeparam name="TResult">
///		The type of the value the command returns on success.
/// </typeparam>
/// <param name="validators">
///		The validators registered for <typeparamref name="TCommand"/>.
/// </param>
public sealed class ValidationBehavior<TCommand, TResult>(
	IEnumerable<IValidator<TCommand>> validators)
		: IPipelineBehavior<TCommand, Result<TResult>>
			where TCommand : ICommand<TResult>
{
	/// <summary>
	///		Validates the command and either returns its validation failures or invokes the rest of the pipeline.
	/// </summary>
	/// <param name="request">
	///		The command to validate.
	/// </param>
	/// <param name="next">
	///		Delegate that invokes the rest of the pipeline and, at its end, the handler.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public async Task<Result<TResult>> HandleAsync(
		TCommand request,
		Func<Task<Result<TResult>>> next,
		CancellationToken cancellationToken)
	{
		var errors = new List<Error>();

		foreach (var validator in validators)
		{
			var validationResult = await validator.ValidateAsync(
				request,
				cancellationToken);

			errors.AddRange(
				validationResult.Errors
					.Select(failure =>
						new Error(
							failure.PropertyName,
							failure.ErrorMessage,
							ErrorType.Validation)));
		}

		if (errors.Count > 0)
		{
			return Result<TResult>.Failure(errors);
		}

		return await next();
	}
}
