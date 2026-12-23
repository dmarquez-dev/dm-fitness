using DMFitness.Domain.Entities.UserSettings;

namespace DMFitness.Application.Common.Interfaces;

/// <summary>
///		Reads and writes the settings of one owner for the settings query and command.
///		Changes are written only by <see cref="SaveChangesAsync"/>, and database failures propagate as exceptions.
/// </summary>
public interface IUserSettingsRepository
{
	/// <summary>
	///		Returns the weight unit the owner has saved, read without tracking, or null when the owner has no settings.
	/// </summary>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the owner.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task<string?> FindWeightUnitAsync(
		string ownerSubject,
		CancellationToken cancellationToken);

	/// <summary>
	///		Returns the owner's settings, tracked so that changes to them are saved, or null when the owner has none.
	/// </summary>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the owner.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task<UserSettings?> GetOwnedAsync(
		string ownerSubject,
		CancellationToken cancellationToken);

	/// <summary>
	///		Starts tracking new settings so that the next save inserts them.
	/// </summary>
	/// <param name="settings">
	///		The settings to add.
	/// </param>
	void Add(UserSettings settings);

	/// <summary>
	///		Writes every pending addition and change to the database.
	/// </summary>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task SaveChangesAsync(CancellationToken cancellationToken);
}
