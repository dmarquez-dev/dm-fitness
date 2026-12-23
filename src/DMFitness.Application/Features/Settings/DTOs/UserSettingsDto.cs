namespace DMFitness.Application.Features.Settings.DTOs;

/// <summary>
///		The settings of the caller.
///		It never carries the owner, an identifier or a timestamp.
/// </summary>
/// <param name="WeightUnit">
///		The unit the caller's weights are shown and entered in, "kg" or "lb".
/// </param>
public record UserSettingsDto(
	string WeightUnit);
