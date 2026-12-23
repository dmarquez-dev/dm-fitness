namespace DMFitness.Domain.Policies;

/// <summary>
///		Defines the validation rules for the fields of a user's settings.
///		Every method returns a <see cref="PolicyResult"/> and never throws, for any input including null.
///		The error of an invalid result begins with the camelCase name of the field it is about.
/// </summary>
public static class UserSettingsPolicy
{
	/// <summary>
	///		The greatest number of characters an owner subject may have, the same limit as <see cref="ExercisePolicy.OwnerSubjectMaxLength"/>.
	/// </summary>
	public const int OwnerSubjectMaxLength = ExercisePolicy.OwnerSubjectMaxLength;

	private const string WeightUnitError = $"weightUnit must be {WeightUnits.Kilograms} or {WeightUnits.Pounds}.";

	/// <summary>
	///		Validates the subject identifier of the user who owns the settings.
	///		It is invalid when null, empty, whitespace or longer than <see cref="OwnerSubjectMaxLength"/> characters.
	/// </summary>
	/// <param name="ownerSubject">
	///		The owner's subject identifier to validate.
	/// </param>
	public static PolicyResult ValidateOwnerSubject(string? ownerSubject)
	{
		if (string.IsNullOrWhiteSpace(ownerSubject))
		{
			return PolicyResult.Invalid("ownerSubject must not be null, empty or whitespace.");
		}

		if (ownerSubject.Length > OwnerSubjectMaxLength)
		{
			return PolicyResult.Invalid($"ownerSubject must be at most {OwnerSubjectMaxLength} characters.");
		}

		return PolicyResult.Valid();
	}

	/// <summary>
	///		Validates a weight unit.
	///		It is valid only when it is exactly one of <see cref="WeightUnits.All"/>, compared ordinally, so letter case and surrounding spaces make it invalid.
	/// </summary>
	/// <param name="weightUnit">
	///		The weight unit to validate, as the caller supplied it.
	/// </param>
	public static PolicyResult ValidateWeightUnit(string? weightUnit)
	{
		var isKnown = WeightUnits.All.Any(unit =>
			string.Equals(
				unit,
				weightUnit,
				StringComparison.Ordinal));

		if (!isKnown)
		{
			return PolicyResult.Invalid(WeightUnitError);
		}

		return PolicyResult.Valid();
	}
}
