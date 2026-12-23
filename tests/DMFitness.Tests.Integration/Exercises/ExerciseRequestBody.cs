using System.Text.Json.Nodes;

namespace DMFitness.Tests.Integration.Exercises;

/// <summary>
///		Builds JSON bodies for POST /api/exercises and PUT /api/exercises/{id}: valid ones, and ones that break exactly one field rule.
/// </summary>
public static class ExerciseRequestBody
{
	/// <summary>
	///		Gets one row per field rule a body can break, as the field's errors key and the way it is broken; <see cref="Breaking"/> builds each.
	///		The rows cover every rule of the body's four fields: a missing, null, blank or too long name, a muscle outside the vocabulary or repeated in one list, and too many, blank or too long instruction steps.
	/// </summary>
	public static TheoryData<string, string> BrokenRules =>
		new()
		{
			{ "name", "empty" },
			{ "name", "whitespace" },
			{ "name", "too-long-after-trimming" },
			{ "name", "missing" },
			{ "name", "null" },
			{ "primaryMuscles", "outside-vocabulary" },
			{ "primaryMuscles", "repeated" },
			{ "secondaryMuscles", "outside-vocabulary" },
			{ "secondaryMuscles", "repeated" },
			{ "instructions", "too-many-steps" },
			{ "instructions", "empty-step" },
			{ "instructions", "whitespace-step" },
			{ "instructions", "step-too-long" }
		};

	/// <summary>
	///		Gets the four errors keys of a body, one per field.
	/// </summary>
	public static IReadOnlyList<string> FieldKeys { get; } =
	[
		"name",
		"primaryMuscles",
		"secondaryMuscles",
		"instructions"
	];

	/// <summary>
	///		Builds a body that sets every field to a valid value.
	/// </summary>
	/// <param name="name">
	///		The name.
	/// </param>
	/// <returns>
	///		The body.
	/// </returns>
	public static JsonObject Valid(string name) =>
		new()
		{
			["name"] = name,
			["primaryMuscles"] = new JsonArray("chest"),
			["secondaryMuscles"] = new JsonArray(
				"shoulders",
				"triceps"),
			["instructions"] = new JsonArray(
				"Stand between the pulleys.",
				"Bring the handles together in front of the chest.")
		};

	/// <summary>
	///		Builds a body that sets every field to a valid value different from <see cref="Valid"/>'s.
	/// </summary>
	/// <param name="name">
	///		The name.
	/// </param>
	/// <returns>
	///		The body.
	/// </returns>
	public static JsonObject Replacement(string name) =>
		new()
		{
			["name"] = name,
			["primaryMuscles"] = new JsonArray(
				"biceps",
				"forearms"),
			["secondaryMuscles"] = new JsonArray("biceps"),
			["instructions"] = new JsonArray(
				"Hold the dumbbells at your sides.",
				"Curl them up.",
				"Lower them slowly.")
		};

	/// <summary>
	///		Builds a valid body named <paramref name="name"/>, then breaks the rule <paramref name="variant"/> of the field <paramref name="key"/>.
	/// </summary>
	/// <param name="name">
	///		The name of the valid body, which a broken name rule replaces.
	/// </param>
	/// <param name="key">
	///		The errors key of the field, as in <see cref="BrokenRules"/>.
	/// </param>
	/// <param name="variant">
	///		The way the field is broken, as in <see cref="BrokenRules"/>.
	/// </param>
	/// <returns>
	///		The body.
	/// </returns>
	/// <exception cref="ArgumentOutOfRangeException">
	///		Thrown for a pair that is not a row of <see cref="BrokenRules"/>.
	/// </exception>
	public static JsonObject Breaking(
		string name,
		string key,
		string variant)
	{
		var body = Valid(name);

		switch (key, variant)
		{
			case ("name", "empty"):
				body["name"] = string.Empty;
				break;
			case ("name", "whitespace"):
				body["name"] = "   ";
				break;
			case ("name", "too-long-after-trimming"):
				body["name"] = " " + new string(
					'a',
					101) + " ";
				break;
			case ("name", "null"):
				body["name"] = null;
				break;
			case ("name", "missing"):
				body.Remove("name");
				break;
			case ("primaryMuscles" or "secondaryMuscles", "outside-vocabulary"):
				body[key] = new JsonArray(
					"chest",
					"pecs");
				break;
			case ("primaryMuscles" or "secondaryMuscles", "repeated"):
				body[key] = new JsonArray(
					"chest",
					"triceps",
					"chest");
				break;
			case ("instructions", "too-many-steps"):
				body["instructions"] = new JsonArray(
				[
					.. Enumerable
						.Range(
							1,
							31)
						.Select(number =>
							(JsonNode?)JsonValue.Create($"Step {number}."))
				]);
				break;
			case ("instructions", "empty-step"):
				body["instructions"] = new JsonArray(
					"Step one.",
					string.Empty);
				break;
			case ("instructions", "whitespace-step"):
				body["instructions"] = new JsonArray(
					"Step one.",
					"   ");
				break;
			case ("instructions", "step-too-long"):
				body["instructions"] = new JsonArray(
					"Step one.",
					new string(
						'a',
						1001));
				break;
			default:
				throw new ArgumentOutOfRangeException(
					nameof(variant),
					$"No rule {variant} of {key}.");
		}

		return body;
	}

	/// <summary>
	///		Builds a body that breaks a rule of every one of the four fields.
	/// </summary>
	/// <returns>
	///		The body.
	/// </returns>
	public static JsonObject BreakingEveryField() =>
		new()
		{
			["name"] = "  ",
			["primaryMuscles"] = new JsonArray("pecs"),
			["secondaryMuscles"] = new JsonArray(
				"lats",
				"lats"),
			["instructions"] = new JsonArray(string.Empty)
		};
}
