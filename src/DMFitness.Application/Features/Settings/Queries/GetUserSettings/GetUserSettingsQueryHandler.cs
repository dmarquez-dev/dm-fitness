using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Settings.DTOs;
using DMFitness.Domain.Policies;

namespace DMFitness.Application.Features.Settings.Queries.GetUserSettings;

/// <summary>
///		Handles the <see cref="GetUserSettingsQuery"/> by reading the caller's saved weight unit from <see cref="IUserSettingsRepository"/>.
/// </summary>
/// <param name="userSettingsRepository">
///		The repository that reads and writes user settings.
/// </param>
public sealed class GetUserSettingsQueryHandler(
	IUserSettingsRepository userSettingsRepository)
		: IQueryHandler<GetUserSettingsQuery, UserSettingsDto>
{
	/// <summary>
	///		Handles the <see cref="GetUserSettingsQuery"/> by returning the caller's saved weight unit, or <see cref="WeightUnits.Default"/> when the caller has no settings.
	///		It never writes, not even on a caller's first read.
	/// </summary>
	/// <param name="query">
	///		The query identifying the caller.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public async Task<UserSettingsDto> HandleAsync(
		GetUserSettingsQuery query,
		CancellationToken cancellationToken)
	{
		var weightUnit = await userSettingsRepository.FindWeightUnitAsync(
			query.OwnerSubject,
			cancellationToken);

		return new UserSettingsDto(weightUnit ?? WeightUnits.Default);
	}
}
