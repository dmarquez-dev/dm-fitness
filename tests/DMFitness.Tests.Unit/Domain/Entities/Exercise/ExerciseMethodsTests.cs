using DMFitness.Domain.Exceptions;
using DMFitness.Domain.Policies;
using ExerciseEntity = DMFitness.Domain.Entities.Exercise.Exercise;

namespace DMFitness.Tests.Unit.Domain.Entities.Exercise;

public class ExerciseMethodsTests
{
	private const string Owner = "a1b2c3d4-owner-subject";

	private const string CreateOperation = "CreateCustom";

	private const string UpdateOperation = "Update";

	public static TheoryData<string> Operations =>
		new(
			CreateOperation,
			UpdateOperation);

	public static TheoryData<string, string?> InvalidNames =>
		ForEachOperation<string?>(
			null,
			"",
			"   ",
			$"  {new string('a', 101)}  ");

	public static TheoryData<string, string, string?> InvalidEnumeratedValues
	{
		get
		{
			var data = new TheoryData<string, string, string?>();

			(string Field, string? Value)[] cases =
			[
				("level", "unknown"),
				("level", ""),
				("level", "Beginner"),
				("level", null),
				("category", "unknown"),
				("category", ""),
				("category", "Strength"),
				("category", null),
				("force", "unknown"),
				("force", ""),
				("force", "Pull"),
				("mechanic", "unknown"),
				("mechanic", ""),
				("mechanic", "Compound"),
				("equipment", "unknown"),
				("equipment", ""),
				("equipment", "Barbell")
			];

			foreach (var operation in new[] { CreateOperation, UpdateOperation })
			{
				foreach (var (fieldName, value) in cases)
				{
					data.Add(
						operation,
						fieldName,
						value);
				}
			}

			return data;
		}
	}

	// The vocabularies are spelled out here rather than read from ExerciseVocabulary, so a value
	// removed from the vocabulary makes these cases fail.
	public static TheoryData<string, string, string?> AcceptedEnumeratedValues
	{
		get
		{
			var data = new TheoryData<string, string, string?>();

			var cases = new Dictionary<string, string?[]>
			{
				["level"] = ["beginner", "intermediate", "expert"],
				["category"] = ["cardio", "olympic weightlifting", "plyometrics", "powerlifting", "strength", "stretching", "strongman"],
				["force"] = ["pull", "push", "static", null],
				["mechanic"] = ["compound", "isolation", null],
				["equipment"] = ["bands", "barbell", "body only", "cable", "dumbbell", "e-z curl bar", "exercise ball", "foam roll", "kettlebells", "machine", "medicine ball", "other", null]
			};

			foreach (var operation in new[] { CreateOperation, UpdateOperation })
			{
				foreach (var (fieldName, values) in cases)
				{
					foreach (var value in values)
					{
						data.Add(
							operation,
							fieldName,
							value);
					}
				}
			}

			return data;
		}
	}

	public static TheoryData<string, string, string?[]> InvalidMuscleLists
	{
		get
		{
			var data = new TheoryData<string, string, string?[]>();

			string?[][] lists =
			[
				["unknown"],
				["Biceps"],
				[""],
				["biceps", null],
				["biceps", "chest", "biceps"]
			];

			foreach (var operation in new[] { CreateOperation, UpdateOperation })
			{
				foreach (var fieldName in new[] { "primaryMuscles", "secondaryMuscles" })
				{
					foreach (var list in lists)
					{
						data.Add(
							operation,
							fieldName,
							list);
					}
				}
			}

			return data;
		}
	}

	public static TheoryData<string, string?[]> InvalidInstructions =>
		ForEachOperation<string?[]>(
			Enumerable.Repeat<string?>("Step.", 31).ToArray(),
			["Step one.", ""],
			["Step one.", "   "],
			["Step one.", null],
			["Step one.", new string('a', 1001)]);

	public static TheoryData<string, string?[]> AcceptedInstructions =>
		ForEachOperation<string?[]>(
			Enumerable.Repeat<string?>("Step.", 30).ToArray(),
			[new string('a', 1000)],
			[]);

	public static TheoryData<string?> InvalidOwnerSubjects =>
		new(
			null,
			"",
			"   ",
			new string('a', 256));

	public static TheoryData<string, string> NullableLists =>
		new()
		{
			{ CreateOperation, "primaryMuscles" },
			{ CreateOperation, "secondaryMuscles" },
			{ CreateOperation, "instructions" },
			{ UpdateOperation, "primaryMuscles" },
			{ UpdateOperation, "secondaryMuscles" },
			{ UpdateOperation, "instructions" }
		};

	public static TheoryData<string, string> PolicyFields
	{
		get
		{
			var data = new TheoryData<string, string>();

			string[] fields =
			[
				"name",
				"level",
				"category",
				"force",
				"mechanic",
				"equipment",
				"primaryMuscles",
				"secondaryMuscles",
				"instructions"
			];

			foreach (var operation in new[] { CreateOperation, UpdateOperation })
			{
				foreach (var fieldName in fields)
				{
					data.Add(
						operation,
						fieldName);
				}
			}

			data.Add(
				CreateOperation,
				"ownerSubject");

			return data;
		}
	}

	[Fact]
	public void CreateCustom_WithValidArguments_SetsOwnerAndLeavesSourceIdNull()
	{
		// Arrange
		var arguments = ExerciseArguments.First;

		// Act
		var exercise = arguments.CreateCustom(Owner);

		// Assert
		exercise.OwnerSubject.Should().Be(Owner);
		exercise.SourceId.Should().BeNull();
		exercise.Id.Should().Be(Guid.Empty);
	}

	[Fact]
	public void CreateCustom_WithValidArguments_LeavesUpdatedAtNull()
	{
		// Arrange
		var arguments = ExerciseArguments.First;

		// Act
		var exercise = arguments.CreateCustom(Owner);

		// Assert
		exercise.UpdatedAt.Should().BeNull();
	}

	[Fact]
	public void CreateCustom_WithPaddedNameAndEveryOptional_StoresNameTrimmedAndEveryOtherValueAsGiven()
	{
		// Arrange
		IReadOnlyList<string> primaryMuscles = ["chest"];
		IReadOnlyList<string> secondaryMuscles = ["shoulders", "triceps"];
		IReadOnlyList<string> instructions = ["  Stand between the pulleys.  ", "Bring the handles together."];

		// Act
		var exercise = ExerciseEntity.CreateCustom(
			Owner,
			"  Cable Fly  ",
			"push",
			"intermediate",
			"isolation",
			"cable",
			primaryMuscles,
			secondaryMuscles,
			instructions,
			"strength");

		// Assert
		exercise.Name.Should().Be("Cable Fly");
		exercise.Force.Should().Be("push");
		exercise.Level.Should().Be("intermediate");
		exercise.Mechanic.Should().Be("isolation");
		exercise.Equipment.Should().Be("cable");
		exercise.PrimaryMuscles.Should().Equal("chest");
		exercise.SecondaryMuscles.Should().Equal("shoulders", "triceps");
		exercise.Instructions.Should().Equal("  Stand between the pulleys.  ", "Bring the handles together.");
		exercise.Category.Should().Be("strength");
	}

	[Fact]
	public void Update_OnCustomExercise_SetsUpdatedAt()
	{
		// Arrange
		var exercise = ExerciseArguments.First.CreateCustom(Owner);

		// Act
		ExerciseArguments.Second.Update(exercise);

		// Assert
		exercise.UpdatedAt.Should().NotBeNull();
		exercise.UpdatedAt!.Value.Should().BeOnOrAfter(exercise.CreatedAt);
	}

	[Fact]
	public void Update_WithEveryFieldChanged_ReplacesEveryFieldExceptOwnerSourceIdIdAndCreatedAt()
	{
		// Arrange
		var exercise = ExerciseArguments.First.CreateCustom(Owner);
		var createdAt = exercise.CreatedAt;
		var second = ExerciseArguments.Second with { Name = "  Kettlebell Swing  " };

		// Act
		second.Update(exercise);

		// Assert
		exercise.Name.Should().Be("Kettlebell Swing");
		exercise.Force.Should().Be("pull");
		exercise.Level.Should().Be("intermediate");
		exercise.Mechanic.Should().Be("compound");
		exercise.Equipment.Should().Be("kettlebells");
		exercise.PrimaryMuscles.Should().Equal("glutes", "hamstrings");
		exercise.SecondaryMuscles.Should().Equal("lower back", "forearms");
		exercise.Instructions.Should().Equal("Hinge at the hips.", "Drive the hips forward.", "Let the bell fall back.");
		exercise.Category.Should().Be("powerlifting");
		exercise.OwnerSubject.Should().Be(Owner);
		exercise.SourceId.Should().BeNull();
		exercise.Id.Should().Be(Guid.Empty);
		exercise.CreatedAt.Should().Be(createdAt);
	}

	[Fact]
	public void Update_OnCatalogExercise_ThrowsDomainExceptionAndChangesNothing()
	{
		// Arrange
		var exercise = new ExerciseEntity(
			"Cable_Crossover",
			"Cable Crossover",
			"push",
			"beginner",
			"isolation",
			"cable",
			["chest"],
			["shoulders"],
			["Stand between the pulleys."],
			"strength");

		// Act
		var exception = Record.Exception(() =>
			ExerciseArguments.Second.Update(exercise));

		// Assert
		exception.Should().BeOfType<DomainException>();
		exercise.SourceId.Should().Be("Cable_Crossover");
		exercise.OwnerSubject.Should().BeNull();
		exercise.Name.Should().Be("Cable Crossover");
		exercise.Force.Should().Be("push");
		exercise.Level.Should().Be("beginner");
		exercise.Mechanic.Should().Be("isolation");
		exercise.Equipment.Should().Be("cable");
		exercise.PrimaryMuscles.Should().Equal("chest");
		exercise.SecondaryMuscles.Should().Equal("shoulders");
		exercise.Instructions.Should().Equal("Stand between the pulleys.");
		exercise.Category.Should().Be("strength");
		exercise.UpdatedAt.Should().BeNull();
	}

	[Fact]
	public void Update_WithInvalidValue_ThrowsDomainExceptionAndChangesNothing()
	{
		// Arrange
		var exercise = ExerciseArguments.First.CreateCustom(Owner);
		var invalid = ExerciseArguments.Second with { Category = "unknown" };

		// Act
		var exception = Record.Exception(() =>
			invalid.Update(exercise));

		// Assert
		exception.Should().BeOfType<DomainException>();
		exercise.Name.Should().Be(ExerciseArguments.First.Name);
		exercise.Force.Should().Be(ExerciseArguments.First.Force);
		exercise.Level.Should().Be(ExerciseArguments.First.Level);
		exercise.Mechanic.Should().Be(ExerciseArguments.First.Mechanic);
		exercise.Equipment.Should().Be(ExerciseArguments.First.Equipment);
		exercise.PrimaryMuscles.Should().Equal(ExerciseArguments.First.PrimaryMuscles);
		exercise.SecondaryMuscles.Should().Equal(ExerciseArguments.First.SecondaryMuscles);
		exercise.Instructions.Should().Equal(ExerciseArguments.First.Instructions);
		exercise.Category.Should().Be(ExerciseArguments.First.Category);
		exercise.UpdatedAt.Should().BeNull();
	}

	[Theory]
	[MemberData(nameof(InvalidNames))]
	public void Apply_WithInvalidName_ThrowsDomainExceptionNamingName(
		string operation,
		string? name)
	{
		// Arrange
		var arguments = ExerciseArguments.Second with { Name = name! };

		// Act
		var exception = Record.Exception(() =>
			Apply(
				operation,
				arguments));

		// Assert
		exception.Should().BeOfType<DomainException>()
			.Which.Message.Should().StartWith("name ");
	}

	[Theory]
	[MemberData(nameof(Operations))]
	public void Apply_WithPaddedNameOfMaximumLength_StoresItTrimmed(string operation)
	{
		// Arrange
		var name = new string('a', 100);
		var arguments = ExerciseArguments.Second with { Name = $"  {name}  " };

		// Act
		var exercise = Apply(
			operation,
			arguments);

		// Assert
		exercise.Name.Should().Be(name);
	}

	[Theory]
	[MemberData(nameof(InvalidEnumeratedValues))]
	public void Apply_WithValueOutsideVocabulary_ThrowsDomainExceptionNamingField(
		string operation,
		string field,
		string? value)
	{
		// Arrange
		var arguments = WithEnumeratedValue(
			ExerciseArguments.Second,
			field,
			value);

		// Act
		var exception = Record.Exception(() =>
			Apply(
				operation,
				arguments));

		// Assert
		exception.Should().BeOfType<DomainException>()
			.Which.Message.Should().StartWith($"{field} ");
	}

	[Theory]
	[MemberData(nameof(AcceptedEnumeratedValues))]
	public void Apply_WithVocabularyValueOrAllowedNull_StoresIt(
		string operation,
		string field,
		string? value)
	{
		// Arrange
		var arguments = WithEnumeratedValue(
			ExerciseArguments.Second,
			field,
			value);

		// Act
		var exercise = Apply(
			operation,
			arguments);

		// Assert
		var stored = field switch
		{
			"level" => exercise.Level,
			"category" => exercise.Category,
			"force" => exercise.Force,
			"mechanic" => exercise.Mechanic,
			_ => exercise.Equipment
		};

		stored.Should().Be(value);
	}

	[Theory]
	[MemberData(nameof(InvalidMuscleLists))]
	public void Apply_WithInvalidMuscleList_ThrowsDomainExceptionNamingList(
		string operation,
		string field,
		string?[] muscles)
	{
		// Arrange
		var arguments = field == "primaryMuscles"
			? ExerciseArguments.Second with { PrimaryMuscles = muscles! }
			: ExerciseArguments.Second with { SecondaryMuscles = muscles! };

		// Act
		var exception = Record.Exception(() =>
			Apply(
				operation,
				arguments));

		// Assert
		exception.Should().BeOfType<DomainException>()
			.Which.Message.Should().StartWith($"{field} ");
	}

	[Theory]
	[MemberData(nameof(Operations))]
	public void Apply_WithSameMuscleInBothLists_StoresBoth(string operation)
	{
		// Arrange
		var arguments = ExerciseArguments.Second with
		{
			PrimaryMuscles = ["biceps", "forearms"],
			SecondaryMuscles = ["forearms"]
		};

		// Act
		var exercise = Apply(
			operation,
			arguments);

		// Assert
		exercise.PrimaryMuscles.Should().Equal("biceps", "forearms");
		exercise.SecondaryMuscles.Should().Equal("forearms");
	}

	[Theory]
	[MemberData(nameof(Operations))]
	public void Apply_WithEveryVocabularyMuscleInEachList_StoresThem(string operation)
	{
		// Arrange
		string[] muscles =
		[
			"abdominals",
			"abductors",
			"adductors",
			"biceps",
			"calves",
			"chest",
			"forearms",
			"glutes",
			"hamstrings",
			"lats",
			"lower back",
			"middle back",
			"neck",
			"quadriceps",
			"shoulders",
			"traps",
			"triceps"
		];

		var arguments = ExerciseArguments.Second with
		{
			PrimaryMuscles = muscles,
			SecondaryMuscles = muscles
		};

		// Act
		var exercise = Apply(
			operation,
			arguments);

		// Assert
		exercise.PrimaryMuscles.Should().Equal(muscles);
		exercise.SecondaryMuscles.Should().Equal(muscles);
	}

	[Theory]
	[MemberData(nameof(InvalidInstructions))]
	public void Apply_WithInvalidInstructions_ThrowsDomainExceptionNamingInstructions(
		string operation,
		string?[] instructions)
	{
		// Arrange
		var arguments = ExerciseArguments.Second with { Instructions = instructions! };

		// Act
		var exception = Record.Exception(() =>
			Apply(
				operation,
				arguments));

		// Assert
		exception.Should().BeOfType<DomainException>()
			.Which.Message.Should().StartWith("instructions ");
	}

	[Theory]
	[MemberData(nameof(AcceptedInstructions))]
	public void Apply_WithInstructionsAtTheLimits_StoresThemAsGiven(
		string operation,
		string?[] instructions)
	{
		// Arrange
		var arguments = ExerciseArguments.Second with { Instructions = instructions! };

		// Act
		var exercise = Apply(
			operation,
			arguments);

		// Assert
		exercise.Instructions.Should().Equal(instructions);
	}

	[Theory]
	[MemberData(nameof(InvalidOwnerSubjects))]
	public void CreateCustom_WithInvalidOwnerSubject_ThrowsDomainExceptionNamingOwnerSubject(string? ownerSubject)
	{
		// Arrange
		var arguments = ExerciseArguments.First;

		// Act
		var exception = Record.Exception(() =>
			arguments.CreateCustom(ownerSubject!));

		// Assert
		exception.Should().BeOfType<DomainException>()
			.Which.Message.Should().StartWith("ownerSubject ");
	}

	[Fact]
	public void CreateCustom_WithOwnerSubjectOfMaximumLength_StoresIt()
	{
		// Arrange
		var ownerSubject = new string('a', 255);

		// Act
		var exercise = ExerciseArguments.First.CreateCustom(ownerSubject);

		// Assert
		exercise.OwnerSubject.Should().Be(ownerSubject);
	}

	[Theory]
	[MemberData(nameof(NullableLists))]
	public void Apply_WithNullList_ThrowsDomainExceptionNamingList(
		string operation,
		string field)
	{
		// Arrange
		var arguments = field switch
		{
			"primaryMuscles" => ExerciseArguments.Second with { PrimaryMuscles = null! },
			"secondaryMuscles" => ExerciseArguments.Second with { SecondaryMuscles = null! },
			_ => ExerciseArguments.Second with { Instructions = null! }
		};

		// Act
		var exception = Record.Exception(() =>
			Apply(
				operation,
				arguments));

		// Assert
		exception.Should().BeOfType<DomainException>()
			.Which.Message.Should().Be($"{field} must not be null.");
	}

	[Theory]
	[MemberData(nameof(PolicyFields))]
	public void Apply_WithInvalidField_ThrowsDomainExceptionCarryingPolicyError(
		string operation,
		string field)
	{
		// Arrange
		var arguments = ExerciseArguments.Second;
		var ownerSubject = Owner;
		PolicyResult expected;

		switch (field)
		{
			case "ownerSubject":
				ownerSubject = "   ";
				expected = ExercisePolicy.ValidateOwnerSubject(ownerSubject);
				break;
			case "name":
				arguments = arguments with { Name = new string('a', 101) };
				expected = ExercisePolicy.ValidateName(arguments.Name);
				break;
			case "level":
				arguments = arguments with { Level = "Expert" };
				expected = ExercisePolicy.ValidateLevel(arguments.Level);
				break;
			case "category":
				arguments = arguments with { Category = "yoga" };
				expected = ExercisePolicy.ValidateCategory(arguments.Category);
				break;
			case "force":
				arguments = arguments with { Force = "twist" };
				expected = ExercisePolicy.ValidateForce(arguments.Force);
				break;
			case "mechanic":
				arguments = arguments with { Mechanic = "hybrid" };
				expected = ExercisePolicy.ValidateMechanic(arguments.Mechanic);
				break;
			case "equipment":
				arguments = arguments with { Equipment = "sled" };
				expected = ExercisePolicy.ValidateEquipment(arguments.Equipment);
				break;
			case "primaryMuscles":
				arguments = arguments with { PrimaryMuscles = ["chest", "chest"] };
				expected = ExercisePolicy.ValidatePrimaryMuscles(arguments.PrimaryMuscles);
				break;
			case "secondaryMuscles":
				arguments = arguments with { SecondaryMuscles = ["wings"] };
				expected = ExercisePolicy.ValidateSecondaryMuscles(arguments.SecondaryMuscles);
				break;
			default:
				arguments = arguments with { Instructions = ["Step one.", " "] };
				expected = ExercisePolicy.ValidateInstructions(arguments.Instructions);
				break;
		}

		// Act
		var exception = Record.Exception(() =>
			Apply(
				operation,
				arguments,
				ownerSubject));

		// Assert
		expected.IsValid.Should().BeFalse();
		exception.Should().BeOfType<DomainException>()
			.Which.Message.Should().Be(expected.Error);
	}

	private static ExerciseEntity Apply(
		string operation,
		ExerciseArguments arguments,
		string ownerSubject = Owner)
	{
		if (operation == CreateOperation)
		{
			return arguments.CreateCustom(ownerSubject);
		}

		var exercise = ExerciseArguments.First.CreateCustom(ownerSubject);
		arguments.Update(exercise);

		return exercise;
	}

	private static ExerciseArguments WithEnumeratedValue(
		ExerciseArguments arguments,
		string field,
		string? value)
	{
		return field switch
		{
			"level" => arguments with { Level = value! },
			"category" => arguments with { Category = value! },
			"force" => arguments with { Force = value },
			"mechanic" => arguments with { Mechanic = value },
			"equipment" => arguments with { Equipment = value },
			_ => throw new ArgumentOutOfRangeException(nameof(field))
		};
	}

	private static TheoryData<string, T> ForEachOperation<T>(params T[] values)
	{
		var data = new TheoryData<string, T>();

		foreach (var operation in new[] { CreateOperation, UpdateOperation })
		{
			foreach (var value in values)
			{
				data.Add(
					operation,
					value);
			}
		}

		return data;
	}
}
