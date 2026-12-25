using DMFitness.Domain.Policies;

namespace DMFitness.Domain.Entities.UserSettings;

/// <summary>
///		Represents the settings one user has saved.
///		A user has at most one, and a user who has saved none reads as having <see cref="WeightUnits.Default"/>.
///		It is created and changed only through its domain methods.
/// </summary>
public sealed partial class UserSettings
	: AuditableEntity
{
	// Assigns the fields, applying no rule. Create calls it after validating, and it is the
	// constructor EF Core binds when it materializes a row.
	private UserSettings(
		string ownerSubject,
		string weightUnit)
	{
		OwnerSubject = ownerSubject;
		WeightUnit = weightUnit;
	}

	/// <summary>
	///		Gets the DM Auth subject identifier ("sub") of the user who owns the settings.
	///		It never changes.
	/// </summary>
	public string OwnerSubject { get; private set; }

	/// <summary>
	///		Gets the unit the user's weights are shown and entered in, one of <see cref="WeightUnits.All"/>.
	/// </summary>
	public string WeightUnit { get; private set; }
}
