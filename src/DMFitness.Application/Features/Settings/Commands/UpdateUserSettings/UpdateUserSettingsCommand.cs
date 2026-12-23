using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Settings.DTOs;

namespace DMFitness.Application.Features.Settings.Commands.UpdateUserSettings;

/// <summary>
///		Saves the caller's settings, creating them on the caller's first save and updating them on every later one.
///		The weight unit carries the value as the HTTP request supplied it, null when absent, and <see cref="UpdateUserSettingsCommandValidator"/> checks it before the handler runs.
/// </summary>
/// <param name="OwnerSubject">
///		The DM Auth subject identifier ("sub") of the caller, who owns the settings.
/// </param>
/// <param name="WeightUnit">
///		The new weight unit; required, and exactly "kg" or "lb".
/// </param>
public record UpdateUserSettingsCommand(
	string OwnerSubject,
	string? WeightUnit)
		: ICommand<UserSettingsDto>;
