using System.Diagnostics.CodeAnalysis;

namespace DMFitness.Domain.Policies;

/// <summary>
///		Represents the outcome of checking a value against a policy.
///		A policy returns it instead of throwing, so the same rules serve both domain construction and pre-validation.
/// </summary>
public sealed class PolicyResult
{
	private static readonly PolicyResult _valid = new(
		true,
		null);

	private PolicyResult(
		bool isValid,
		string? error)
	{
		IsValid = isValid;
		Error = error;
	}

	/// <summary>
	///		Gets a value indicating whether the checked value satisfies every rule of the policy.
	/// </summary>
	[MemberNotNullWhen(
		false,
		nameof(Error))]
	public bool IsValid { get; }

	/// <summary>
	///		Gets the reason the checked value was rejected, or null when it is valid.
	///		It is one sentence that begins with the camelCase name of the field it is about.
	/// </summary>
	public string? Error { get; }

	/// <summary>
	///		Returns a result stating that the checked value satisfies every rule.
	/// </summary>
	public static PolicyResult Valid() =>
		_valid;

	/// <summary>
	///		Returns a result stating that the checked value breaks a rule.
	/// </summary>
	/// <param name="error">
	///		One sentence that begins with the camelCase name of the field and states the rule the value breaks.
	/// </param>
	/// <exception cref="ArgumentException">
	///		Thrown when <paramref name="error"/> is null, empty or whitespace.
	/// </exception>
	public static PolicyResult Invalid(string error)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(error);

		return new(
			false,
			error);
	}
}
