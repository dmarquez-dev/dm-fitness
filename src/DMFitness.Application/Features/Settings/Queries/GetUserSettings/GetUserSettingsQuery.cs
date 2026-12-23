using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Settings.DTOs;

namespace DMFitness.Application.Features.Settings.Queries.GetUserSettings;

/// <summary>
///		Requests the caller's settings.
///		It always answers: a caller who has saved no settings reads as the defaults.
/// </summary>
/// <param name="OwnerSubject">
///		The DM Auth subject identifier ("sub") of the caller.
/// </param>
public record GetUserSettingsQuery(
	string OwnerSubject)
		: IQuery<UserSettingsDto>;
