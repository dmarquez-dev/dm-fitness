<!-- frozen: 20261222-2319-custom-exercises, Gate 2 -->

# Server contract: domain, DTOs, schema, test helpers

Declarations only. C# has no body-free form for classes, so the members are listed as
signatures in fenced blocks; each names the source-tree file that ships it, which consumers
import. XML documentation, formatting and file layout follow the backend discipline and are not
repeated here.

## 1. Domain API (implemented by T1; consumed by T2 and T3)

### `src/DMFitness.Domain/Policies/PolicyResult.cs`

```csharp
namespace DMFitness.Domain.Policies;

public sealed class PolicyResult
{
	public bool IsValid { get; }

	// Null when IsValid is true. Otherwise one sentence that begins with the camelCase name of the
	// field it is about, for example "name must be at most 100 characters after trimming."
	public string? Error { get; }

	public static PolicyResult Valid();

	public static PolicyResult Invalid(string error);
}
```

### `src/DMFitness.Domain/Policies/ExerciseVocabulary.cs`

The server's only declaration of the six vocabularies. Order is the order shown; comparison is
ordinal (exact, lowercase).

```csharp
namespace DMFitness.Domain.Policies;

public static class ExerciseVocabulary
{
	// beginner, intermediate, expert
	public static IReadOnlyList<string> Levels { get; }

	// cardio, olympic weightlifting, plyometrics, powerlifting, strength, stretching, strongman
	public static IReadOnlyList<string> Categories { get; }

	// pull, push, static
	public static IReadOnlyList<string> Forces { get; }

	// compound, isolation
	public static IReadOnlyList<string> Mechanics { get; }

	// bands, barbell, body only, cable, dumbbell, e-z curl bar, exercise ball, foam roll,
	// kettlebells, machine, medicine ball, other
	public static IReadOnlyList<string> Equipment { get; }

	// abdominals, abductors, adductors, biceps, calves, chest, forearms, glutes, hamstrings, lats,
	// lower back, middle back, neck, quadriceps, shoulders, traps, triceps
	public static IReadOnlyList<string> Muscles { get; }
}
```

### `src/DMFitness.Domain/Policies/ExercisePolicy.cs`

Every `Validate*` method returns a result and never throws, for any input including null.
A null list is valid and means the empty list. The Error of an invalid result begins with the
field name shown in the comment.

```csharp
namespace DMFitness.Domain.Policies;

public static class ExercisePolicy
{
	public const int NameMaxLength = 100;

	// OpenID Connect Core 1.0, section 2: "sub" must not exceed 255 ASCII characters.
	public const int OwnerSubjectMaxLength = 255;

	public const int InstructionsMaxCount = 30;

	public const int InstructionMaxLength = 1000;

	// "ownerSubject": invalid when null, empty, whitespace or longer than 255 characters.
	public static PolicyResult ValidateOwnerSubject(string? ownerSubject);

	// "name": invalid when null, empty or whitespace, or longer than 100 characters after trimming.
	public static PolicyResult ValidateName(string? name);

	// "level": invalid when null or not in ExerciseVocabulary.Levels.
	public static PolicyResult ValidateLevel(string? level);

	// "category": invalid when null or not in ExerciseVocabulary.Categories.
	public static PolicyResult ValidateCategory(string? category);

	// "force": valid when null; otherwise invalid when not in ExerciseVocabulary.Forces.
	public static PolicyResult ValidateForce(string? force);

	// "mechanic": valid when null; otherwise invalid when not in ExerciseVocabulary.Mechanics.
	public static PolicyResult ValidateMechanic(string? mechanic);

	// "equipment": valid when null; otherwise invalid when not in ExerciseVocabulary.Equipment.
	public static PolicyResult ValidateEquipment(string? equipment);

	// "primaryMuscles": invalid when an element is null or not in ExerciseVocabulary.Muscles, or
	// when a muscle appears more than once in the list.
	public static PolicyResult ValidatePrimaryMuscles(IReadOnlyList<string?>? primaryMuscles);

	// "secondaryMuscles": the same rules as ValidatePrimaryMuscles. A muscle in both lists is
	// valid in each.
	public static PolicyResult ValidateSecondaryMuscles(IReadOnlyList<string?>? secondaryMuscles);

	// "instructions": invalid when it holds more than 30 elements, or an element is null, empty,
	// whitespace, or longer than 1000 characters as given (not trimmed).
	public static PolicyResult ValidateInstructions(IReadOnlyList<string?>? instructions);
}
```

### `src/DMFitness.Domain/Entities/Exercise/Exercise.cs` and `ExerciseMethods.cs`

```csharp
namespace DMFitness.Domain.Entities.Exercise;

public sealed partial class Exercise
	: AuditableEntity
{
	// Unchanged signature and behaviour: the catalog constructor the seeder calls. It leaves
	// OwnerSubject null and applies none of ExercisePolicy's rules.
	public Exercise(
		string sourceId,
		string name,
		string? force,
		string level,
		string? mechanic,
		string? equipment,
		IReadOnlyList<string> primaryMuscles,
		IReadOnlyList<string> secondaryMuscles,
		IReadOnlyList<string> instructions,
		string category);

	// The catalog slug; null for a custom exercise.
	public string? SourceId { get; private set; }

	// DM Auth's "sub" of the owner; null for a catalog exercise, set for a custom one.
	// A row is custom exactly when this is not null; queries test it, there is no mapped flag.
	public string? OwnerSubject { get; private set; }

	// Name, Force, Level, Mechanic, Equipment, PrimaryMuscles, SecondaryMuscles, Instructions,
	// Category, Id, CreatedAt: unchanged declarations. UpdatedAt comes from AuditableEntity.

	// Creates a custom exercise. Applies every ExercisePolicy rule, ownerSubject included, and
	// throws DomainException carrying the first failing rule's Error, so the message names the
	// field. A null list throws DomainException naming the list. Stores name trimmed and every
	// other value as given. SourceId is null; UpdatedAt is null; Id is left empty for EF Core.
	public static Exercise CreateCustom(
		string ownerSubject,
		string name,
		string? force,
		string level,
		string? mechanic,
		string? equipment,
		IReadOnlyList<string> primaryMuscles,
		IReadOnlyList<string> secondaryMuscles,
		IReadOnlyList<string> instructions,
		string category);

	// Replaces every field except OwnerSubject, SourceId, Id and CreatedAt, with the same rules,
	// trimming and exceptions as CreateCustom, then sets UpdatedAt. Throws DomainException,
	// changing nothing, when called on a catalog exercise (OwnerSubject null).
	public void Update(
		string name,
		string? force,
		string level,
		string? mechanic,
		string? equipment,
		IReadOnlyList<string> primaryMuscles,
		IReadOnlyList<string> secondaryMuscles,
		IReadOnlyList<string> instructions,
		string category);
}
```

`DomainException` is unchanged (`src/DMFitness.Domain/Exceptions/DomainException.cs`).

## 2. Response DTOs (implemented by T3; consumed by T4)

Files under `src/DMFitness.Application/Features/Exercises/DTOs/`. JSON names are the camelCase
property names (`isCustom`). No DTO carries the owner.

```csharp
namespace DMFitness.Application.Features.Exercises.DTOs;

// ExerciseSummaryDto.cs
public record ExerciseSummaryDto(
	Guid Id,
	string Name,
	string Level,
	string Category,
	string? Equipment,
	IReadOnlyList<string> PrimaryMuscles,
	bool IsCustom);

// ExerciseDto.cs
public record ExerciseDto(
	Guid Id,
	string Name,
	string? Force,
	string Level,
	string? Mechanic,
	string? Equipment,
	IReadOnlyList<string> PrimaryMuscles,
	IReadOnlyList<string> SecondaryMuscles,
	IReadOnlyList<string> Instructions,
	string Category,
	bool IsCustom);

// ExercisePageDto.cs: unchanged.
```

## 3. Schema of dbo.Exercises after migration `AddCustomExercises` (implemented by T2; relied on by T3 and T4)

One migration, named `AddCustomExercises`, after `20261218233429_AddDataProtectionKeys`.

| Column | Type | Null | Collation |
|---|---|---|---|
| `OwnerSubject` (new) | `nvarchar(255)` | yes | `Latin1_General_100_BIN2` (a `sub` is compared exactly, letter case included) |
| `SourceId` | `nvarchar(100)` | yes (was no) | unchanged |
| `Name` | `nvarchar(100)` | no | `Latin1_General_100_CI_AS_SC` (case-insensitive, accent-sensitive) |
| `UpdatedAt` (new) | `datetimeoffset` | yes | n/a |

Every other column is unchanged. Indexes T3 and T4 may rely on by name:

| Index | Unique | Key | Filter |
|---|---|---|---|
| `IX_Exercises_SourceId` | yes | `SourceId` | `[SourceId] IS NOT NULL` |
| `IX_Exercises_OwnerSubject_Name` | yes | `OwnerSubject`, `Name` | `[OwnerSubject] IS NOT NULL` |

T2 also creates or alters an explicitly named index serving the list query (catalog rows plus one
owner's rows, ordered by `Name` then `Id`); its name and shape are T2's.

What T3 relies on: comparing `Name` to a parameter in SQL (equality, or the `LIKE` EF Core emits
for `string.Contains`) ignores letter case for every script and keeps accents, through the
column's collation, with no `LOWER`/`ToLower` on either side. A second row with the same
`OwnerSubject` and a `Name` equal under that collation fails with SQL Server error 2601 naming
`IX_Exercises_OwnerSubject_Name`; T3 answers that race as an unhandled exception (500), and
prevents it in the normal path with its own check (409).

## 4. Persistence test helpers (owned by T2; consumed by T4)

Under `tests/DMFitness.Tests.Integration/Persistence/`. T2 may add members; it does not rename or
remove these, and keeps their behaviour:

```csharp
namespace DMFitness.Tests.Integration.Persistence;

public static class ExerciseSeedFile
{
	// Every seed record, in file order. ExerciseFields keeps SourceId, Name, Level, Category,
	// Equipment and PrimaryMuscles with their current types.
	public static IReadOnlyList<ExerciseFields> Records { get; }
}

public static class ExerciseTable
{
	// Every row of dbo.Exercises in "ORDER BY Name, Id" order, each with Id and Fields
	// (ExerciseRow and ExerciseFields keep their current members and types). Its callers use it on
	// tables holding catalog rows only; nothing here promises it reads a custom row (SourceId null).
	public static Task<IReadOnlyList<ExerciseRow>> ReadAllAsync(
		string connectionString,
		CancellationToken cancellationToken);
}
```
