using DMFitness.Application.Common.Interfaces;
using DMFitness.Domain.Entities.UserSettings;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Infrastructure.Persistence.Repositories;

/// <summary>
///		Reads and writes one owner's settings in SQL Server through the request's database context.
/// </summary>
/// <param name="dbContext">
///		The database context that tracks and saves the settings.
/// </param>
internal sealed class UserSettingsRepository(
	FitnessDbContext dbContext)
		: IUserSettingsRepository
{
	/// <summary>
	///		Returns the owner's saved weight unit, selecting only that column without tracking, or null when the owner has no settings.
	///		The owner is compared in SQL against the OwnerSubject column.
	/// </summary>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the owner.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The weight unit, or null.
	/// </returns>
	public Task<string?> FindWeightUnitAsync(
		string ownerSubject,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(ownerSubject);

		return dbContext.UserSettings
			.AsNoTracking()
			.Where(settings =>
				settings.OwnerSubject == ownerSubject)
			.Select(settings =>
				settings.WeightUnit)
			.FirstOrDefaultAsync(cancellationToken);
	}

	/// <summary>
	///		Returns the owner's tracked settings, or null when the owner has none.
	///		The owner is compared in SQL against the OwnerSubject column.
	/// </summary>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the owner.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The tracked settings, or null.
	/// </returns>
	public Task<UserSettings?> GetOwnedAsync(
		string ownerSubject,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(ownerSubject);

		return dbContext.UserSettings
			.Where(settings =>
				settings.OwnerSubject == ownerSubject)
			.FirstOrDefaultAsync(cancellationToken);
	}

	/// <summary>
	///		Starts tracking the settings as added; EF Core generates their sequential identifier here.
	/// </summary>
	/// <param name="settings">
	///		The settings to add.
	/// </param>
	public void Add(UserSettings settings)
	{
		ArgumentNullException.ThrowIfNull(settings);

		dbContext.UserSettings.Add(settings);
	}

	/// <summary>
	///		Saves every pending change of the database context.
	/// </summary>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public Task SaveChangesAsync(CancellationToken cancellationToken) =>
		dbContext.SaveChangesAsync(cancellationToken);
}
