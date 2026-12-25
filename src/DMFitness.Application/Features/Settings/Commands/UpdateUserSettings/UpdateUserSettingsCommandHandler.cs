using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Common.Results;
using DMFitness.Application.Features.Settings.DTOs;
using DMFitness.Domain.Entities.UserSettings;

namespace DMFitness.Application.Features.Settings.Commands.UpdateUserSettings;

/// <summary>
///		Handles the <see cref="UpdateUserSettingsCommand"/> by creating or updating the caller's settings.
/// </summary>
/// <param name="userSettingsRepository">
///		The repository that reads and writes user settings.
/// </param>
public sealed class UpdateUserSettingsCommandHandler(
	IUserSettingsRepository userSettingsRepository)
		: ICommandHandler<UpdateUserSettingsCommand, UserSettingsDto>
{
	/// <summary>
	///		Handles the <see cref="UpdateUserSettingsCommand"/> by adding new settings when the caller has none, or changing the weight unit of the caller's settings, then saving once and returning the saved unit.
	///		Saving the unit already saved changes nothing stored.
	/// </summary>
	/// <param name="command">
	///		The validated command carrying the owner and the new weight unit.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public async Task<Result<UserSettingsDto>> HandleAsync(
		UpdateUserSettingsCommand command,
		CancellationToken cancellationToken)
	{
		// The validator has rejected a null weight unit before this handler runs.
		var weightUnit = command.WeightUnit!;

		var settings = await userSettingsRepository.GetOwnedAsync(
			command.OwnerSubject,
			cancellationToken);

		if (settings is null)
		{
			settings = UserSettings.Create(
				command.OwnerSubject,
				weightUnit);

			userSettingsRepository.Add(settings);
		}
		else
		{
			settings.ChangeWeightUnit(weightUnit);
		}

		await userSettingsRepository.SaveChangesAsync(cancellationToken);

		return Result<UserSettingsDto>.Success(new UserSettingsDto(settings.WeightUnit));
	}
}
