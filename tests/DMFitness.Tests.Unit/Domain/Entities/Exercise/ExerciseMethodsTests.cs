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
	public void CreateCustom_WithPaddedName_StoresNameTrimmedAndEveryOtherValueAsGiven()
	{
		// Arrange
		IReadOnlyList<string> primaryMuscles = ["chest"];
		IReadOnlyList<string> secondaryMuscles = ["shoulders", "triceps"];
		IReadOnlyList<string> instructions = ["  Stand between the pulleys.  ", "Bring the handles together."];

		// Act
		var exercise = ExerciseEntity.CreateCustom(
			Owner,
			"  Cable Fly  ",
			primaryMuscles,
			secondaryMuscles,
			instructions);

		// Assert
		exercise.Name.Should().Be("Cable Fly");
		exercise.PrimaryMuscles.Should().Equal("chest");
		exercise.SecondaryMuscles.Should().Equal("shoulders", "triceps");
		exercise.Instructions.Should().Equal("  Stand between the pulleys.  ", "Bring the handles together.");
	}

	[Fact]
	public void CreateCustom_WithOnlyOwnerAndNameAndThreeEmptyLists_StoresTrimmedNameAndThreeEmptyLists()
	{
		// Arrange
		// Act
		var exercise = ExerciseEntity.CreateCustom(
			Owner,
			"  Plank  ",
			[],
			[],
			[]);

		// Assert
		exercise.Name.Should().Be("Plank");
		exercise.PrimaryMuscles.Should().BeEmpty();
		exercise.SecondaryMuscles.Should().BeEmpty();
		exercise.Instructions.Should().BeEmpty();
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
		exercise.PrimaryMuscles.Should().Equal("glutes", "hamstrings");
		exercise.SecondaryMuscles.Should().Equal("lower back", "forearms");
		exercise.Instructions.Should().Equal("Hinge at the hips.", "Drive the hips forward.", "Let the bell fall back.");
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
			["chest"],
			["shoulders"],
			["Stand between the pulleys."]);

		// Act
		var exception = Record.Exception(() =>
			ExerciseArguments.Second.Update(exercise));

		// Assert
		exception.Should().BeOfType<DomainException>();
		exercise.SourceId.Should().Be("Cable_Crossover");
		exercise.OwnerSubject.Should().BeNull();
		exercise.Name.Should().Be("Cable Crossover");
		exercise.PrimaryMuscles.Should().Equal("chest");
		exercise.SecondaryMuscles.Should().Equal("shoulders");
		exercise.Instructions.Should().Equal("Stand between the pulleys.");
		exercise.UpdatedAt.Should().BeNull();
	}

	[Fact]
	public void Update_WithInvalidValue_ThrowsDomainExceptionAndChangesNothing()
	{
		// Arrange
		var exercise = ExerciseArguments.First.CreateCustom(Owner);

		// Instructions are validated last, so every other field of the update is valid and checked first.
		var invalid = ExerciseArguments.Second with { Instructions = ["Step one.", " "] };

		// Act
		var exception = Record.Exception(() =>
			invalid.Update(exercise));

		// Assert
		exception.Should().BeOfType<DomainException>();
		exercise.Name.Should().Be(ExerciseArguments.First.Name);
		exercise.PrimaryMuscles.Should().Equal(ExerciseArguments.First.PrimaryMuscles);
		exercise.SecondaryMuscles.Should().Equal(ExerciseArguments.First.SecondaryMuscles);
		exercise.Instructions.Should().Equal(ExerciseArguments.First.Instructions);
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
