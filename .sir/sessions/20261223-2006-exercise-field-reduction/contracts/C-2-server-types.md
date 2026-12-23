<!-- frozen: 20261223-2006-exercise-field-reduction, Gate 2 -->

# C-2 Server types shared across tasks

Producer: T1. Consumers: T2 (the EF model its migration is generated from), T3 (integration tests).

Declarations only, and only those another task consumes; T1's internal types (commands, queries, criteria, validators, `ExercisePolicy`, the repository, `ExerciseRequest`) are governed by C-1 and T1's acceptance criteria, not by this contract. Each declaration lives in the source file named beside it, which T1 owns; consumers import that file and never re-declare it.

## Entity — `src/DMFitness.Domain/Entities/Exercise/Exercise.cs`, `ExerciseMethods.cs`

```csharp
public static Exercise CreateCustom(string ownerSubject, string name, IReadOnlyList<string> primaryMuscles, IReadOnlyList<string> secondaryMuscles, IReadOnlyList<string> instructions);

public void Update(string name, IReadOnlyList<string> primaryMuscles, IReadOnlyList<string> secondaryMuscles, IReadOnlyList<string> instructions);
```

- Properties kept: `Id`, `SourceId`, `OwnerSubject`, `Name`, `PrimaryMuscles`, `SecondaryMuscles`, `Instructions`, `CreatedAt`, `UpdatedAt`. Properties `Force`, `Level`, `Mechanic`, `Equipment`, `Category` do not exist.
- The catalog constructor is T1's own (the seeder and T1's unit tests are its only callers) and is governed by T1's criteria, not by this contract.
- Error cases, unchanged: `CreateCustom` and `Update` throw `DomainException` carrying the policy error for an invalid owner, name, muscle list or instructions; `Update` on a catalog exercise throws `DomainException` and changes nothing.

## Vocabulary — `src/DMFitness.Domain/Policies/ExerciseVocabulary.cs`

`public static IReadOnlyList<string> Muscles { get; }` — unchanged, 17 entries, read-only. `Levels`, `Categories`, `Forces`, `Mechanics`, `Equipment` do not exist.

## DTOs — `src/DMFitness.Application/Features/Exercises/DTOs/`

```csharp
public record ExerciseSummaryDto(Guid Id, string Name, IReadOnlyList<string> PrimaryMuscles, bool IsCustom);                     // ExerciseSummaryDto.cs
public record ExerciseDto(Guid Id, string Name, IReadOnlyList<string> PrimaryMuscles, IReadOnlyList<string> SecondaryMuscles,
	IReadOnlyList<string> Instructions, bool IsCustom);                                                                          // ExerciseDto.cs
```

`ExercisePageDto` is unchanged. Serialised, these are C-1's `ExerciseSummary`, `Exercise` and `ExercisePage`.

## EF model — `src/DMFitness.Infrastructure/Persistence/Configurations/ExerciseConfiguration.cs`

Maps no `Force`, `Level`, `Mechanic`, `Equipment` or `Category` property. Every other column mapping, key, index, filter, include, collation and constraint name is unchanged, so the model differs from the `AddCustomExercises` snapshot by the five columns only (C-3).

## Seed — `src/DMFitness.Infrastructure/Persistence/Seed/ExerciseSeeder.cs`

`ExerciseSeeder.ResourceName` is unchanged. The seeder stores `SourceId` (from `id`), `Name`, `PrimaryMuscles`, `SecondaryMuscles`, `Instructions` from each record of `exercises.json`; the file is unchanged and its `force`, `level`, `mechanic`, `equipment`, `category` properties are not read.
