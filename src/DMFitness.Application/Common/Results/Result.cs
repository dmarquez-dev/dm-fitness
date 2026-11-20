namespace DMFitness.Application.Common.Results;

/// <summary>
///		Represents the outcome of a command: a value on success, or one or more errors on failure.
/// </summary>
/// <typeparam name="T">
///		The type of the value returned on success.
/// </typeparam>
public sealed class Result<T>
{
	private Result(
		bool isSuccess,
		T? value,
		IReadOnlyList<Error> errors)
	{
		IsSuccess = isSuccess;
		Value = value;
		Errors = errors;
	}

	/// <summary>
	///		Gets a value indicating whether the operation succeeded.
	/// </summary>
	public bool IsSuccess { get; }

	/// <summary>
	///		Gets the value returned by a successful operation.
	///		It is the default value of <typeparamref name="T"/> on failure.
	/// </summary>
	public T? Value { get; }

	/// <summary>
	///		Gets the errors of a failed operation.
	///		It is empty on success and non-empty on failure.
	/// </summary>
	public IReadOnlyList<Error> Errors { get; }

	/// <summary>
	///		Creates a successful result carrying the given value.
	/// </summary>
	/// <param name="value">
	///		The value returned by the operation.
	/// </param>
	public static Result<T> Success(T value) =>
		new(
			true,
			value,
			[]);

	/// <summary>
	///		Creates a failed result carrying a single error.
	/// </summary>
	/// <param name="error">
	///		The error that caused the failure.
	/// </param>
	public static Result<T> Failure(Error error) =>
		Failure([error]);

	/// <summary>
	///		Creates a failed result carrying every given error.
	/// </summary>
	/// <param name="errors">
	///		The errors that caused the failure.
	///		The list must not be null or empty.
	/// </param>
	/// <exception cref="ArgumentNullException">
	///		Thrown when <paramref name="errors"/> is null.
	/// </exception>
	/// <exception cref="ArgumentOutOfRangeException">
	///		Thrown when <paramref name="errors"/> is empty.
	/// </exception>
	public static Result<T> Failure(IReadOnlyList<Error> errors)
	{
		ArgumentNullException.ThrowIfNull(errors);
		ArgumentOutOfRangeException.ThrowIfZero(errors.Count);

		return new(
			false,
			default,
			errors);
	}
}
