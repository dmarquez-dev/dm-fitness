namespace DMFitness.Web.Features.Settings.Requests;

/// <summary>
///		The JSON body of PUT /api/settings.
///		The member is nullable so that a missing or null weight unit reaches the command validator, which reports it under "weightUnit"; unknown properties, an owner or an id among them, are ignored.
/// </summary>
/// <param name="WeightUnit">
///		The new weight unit; required, and exactly "kg" or "lb".
/// </param>
public sealed record UserSettingsRequest(
	string? WeightUnit);
