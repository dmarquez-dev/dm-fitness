namespace DMFitness.Domain.Policies;

/// <summary>
///		Declares the units a user's weights may be shown and entered in.
///		Each unit is stored as its lowercase symbol and compared ordinally.
/// </summary>
public static class WeightUnits
{
	/// <summary>
	///		The symbol of kilograms.
	/// </summary>
	public const string Kilograms = "kg";

	/// <summary>
	///		The symbol of pounds.
	/// </summary>
	public const string Pounds = "lb";

	/// <summary>
	///		The unit of a user who has saved no settings.
	/// </summary>
	public const string Default = Kilograms;

	/// <summary>
	///		Gets every unit a user may choose, kilograms first.
	/// </summary>
	public static IReadOnlyList<string> All { get; } =
	[
		Kilograms,
		Pounds
	];
}
