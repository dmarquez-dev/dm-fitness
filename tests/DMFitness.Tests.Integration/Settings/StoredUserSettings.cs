namespace DMFitness.Tests.Integration.Settings;

/// <summary>
///		One row of dbo.UserSettings, read with plain SQL.
/// </summary>
/// <param name="Id">
///		The row's primary key.
/// </param>
/// <param name="WeightUnit">
///		The stored weight unit.
/// </param>
/// <param name="UpdatedAt">
///		The last-modified time, or null when the unit has never been changed since the row was created.
/// </param>
public sealed record StoredUserSettings(
	Guid Id,
	string WeightUnit,
	DateTimeOffset? UpdatedAt);
