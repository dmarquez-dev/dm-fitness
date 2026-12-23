using System.Text.Json.Nodes;

namespace DMFitness.Tests.Integration.Exercises;

/// <summary>
///		Builds JSON bodies for POST /api/exercises and PUT /api/exercises/{id}: valid ones, and ones that break exactly one field rule.
/// </summary>
public static class ExerciseRequestBody
{
	/// <summary>
	///		Gets one row per field rule a body can break, as the field's errors key and the way it is broken; <see cref="Breaking"/> builds each.
	///		The rows cover every rule of the body's fields: a blank or too long name, every enumerated value outside its vocabulary, too many, blank or too long instruction steps, a muscle repeated in one list, and a missing name, level or category.
	/// </summary>
	public static TheoryData<string, string> BrokenRules =>
		new()
		{
			{ "name", "empty" },
			{ "name", "whitespace" },
			{ "name", "too-long-after-trimming" },
			{ "name", "missing" },
			{ "name", "null" },
			{ "level", "outside-vocabulary" },
			{ "level", "missing" },
			{ "category", "outside-vocabulary" },
			{ "category", "missing" },
			{ "force", "outside-vocabulary" },
			{ "force", "empty-string" },
			{ "mechanic", "outside-vocabulary" },
			{ "equipment", "outside-vocabulary" },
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
	///		Gets the nine errors keys of a body, one per field.
	/// </summary>
	public static IReadOnlyList<string> FieldKeys { get; } =
	[
		"name",
		"force",
		"level",
		"mechanic",
		"equipment",
		"primaryMuscles",
		"secondaryMuscles",
		"instructions",
		"category"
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
			["force"] = "push",
			["level"] = "beginner",
			["mechanic"] = "compound",
			["equipment"] = "cable",
			["primaryMuscles"] = new JsonArray("chest"),
			["secondaryMuscles"] = new JsonArray(
				"shoulders",
				"triceps"),
			["instructions"] = new JsonArray(
				"Stand between the pulleys.",
				"Bring the handles together in front of the chest."),
			["category"] = "strength"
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
			["force"] = "pull",
			["level"] = "expert",
			["mechanic"] = "isolation",
			["equipment"] = "dumbbell",
			["primaryMuscles"] = new JsonArray(
				"biceps",
				"forearms"),
			["secondaryMuscles"] = new JsonArray("biceps"),
			["instructions"] = new JsonArray(
				"Hold the dumbbells at your sides.",
				"Curl them up.",
				"Lower them slowly."),
			["category"] = "powerlifting"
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
			case ("level", "outside-vocabulary"):
				body["level"] = "Beginner";
				break;
			case ("category", "outside-vocabulary"):
				body["category"] = "crossfit";
				break;
			case ("force", "outside-vocabulary"):
				body["force"] = "press";
				break;
			case ("force", "empty-string"):
				body["force"] = string.Empty;
				break;
			case ("mechanic", "outside-vocabulary"):
				body["mechanic"] = "isolated";
				break;
			case ("equipment", "outside-vocabulary"):
				body["equipment"] = "smith machine";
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
			case ("name" or "level" or "category", "missing"):
				body.Remove(key);
				break;
			default:
				throw new ArgumentOutOfRangeException(
					nameof(variant),
					$"No rule {variant} of {key}.");
		}

		return body;
	}

	/// <summary>
	///		Builds a body that breaks a rule of every one of the nine fields.
	/// </summary>
	/// <returns>
	///		The body.
	/// </returns>
	public static JsonObject BreakingEveryField() =>
		new()
		{
			["name"] = "  ",
			["force"] = "press",
			["level"] = "novice",
			["mechanic"] = "isolated",
			["equipment"] = "smith machine",
			["primaryMuscles"] = new JsonArray("pecs"),
			["secondaryMuscles"] = new JsonArray(
				"lats",
				"lats"),
			["instructions"] = new JsonArray(string.Empty),
			["category"] = "crossfit"
		};
}
