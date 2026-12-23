using DMFitness.Domain.Exceptions;
using DMFitness.Domain.Policies;

namespace DMFitness.Domain.Entities.UserSettings;

public sealed partial class UserSettings
{
	/// <summary>
	///		Creates the settings of one user, applying every rule of <see cref="UserSettingsPolicy"/>, and stores each value as given.
	///		The new settings have no <see cref="AuditableEntity.UpdatedAt"/>, and their identifier is left empty for the persistence layer to generate.
	/// </summary>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the user who owns the settings.
	/// </param>
	/// <param name="weightUnit">
	///		The unit the user's weights are shown and entered in.
	/// </param>
	/// <returns>
	///		The new settings.
	/// </returns>
	/// <exception cref="DomainException">
	///		Thrown when a value breaks a rule of <see cref="UserSettingsPolicy"/>, carrying the first failing rule's error, which names the field.
	///		The owner subject is checked first.
	/// </exception>
	public static UserSettings Create(
		string ownerSubject,
		string weightUnit)
	{
		Require(UserSettingsPolicy.ValidateOwnerSubject(ownerSubject));
		Require(UserSettingsPolicy.ValidateWeightUnit(weightUnit));

		return new UserSettings(
			ownerSubject,
			weightUnit);
	}

	/// <summary>
	///		Changes the weight unit and records the modification time.
	///		A unit equal to the current one changes nothing, the modification time included.
	///		Nothing changes when an exception is thrown.
	/// </summary>
	/// <param name="weightUnit">
	///		The new unit the user's weights are shown and entered in.
	/// </param>
	/// <exception cref="DomainException">
	///		Thrown when <paramref name="weightUnit"/> breaks the weight unit rule of <see cref="UserSettingsPolicy"/>, carrying its error.
	/// </exception>
	public void ChangeWeightUnit(string weightUnit)
	{
		Require(UserSettingsPolicy.ValidateWeightUnit(weightUnit));

		if (string.Equals(
			WeightUnit,
			weightUnit,
			StringComparison.Ordinal))
		{
			return;
		}

		WeightUnit = weightUnit;

		Touch();
	}

	private static void Require(PolicyResult result)
	{
		if (!result.IsValid)
		{
			throw new DomainException(result.Error);
		}
	}
}
