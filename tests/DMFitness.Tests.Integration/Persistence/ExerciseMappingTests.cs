using DMFitness.Domain.Entities.Exercise;
using DMFitness.Tests.Integration.Common.SqlServer;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Covers that a custom exercise round-trips through the application's EF Core mapping on a real SQL Server.
///		Each test gets its own database, migrated before the test and dropped after it.
/// </summary>
public class ExerciseMappingTests
	: IAsyncLifetime
{
	private SqlServerTestDatabase? _database;

	private SqlServerTestDatabase Database =>
		_database ?? throw new InvalidOperationException("The test database was not created.");

	/// <summary>
	///		Creates this test's database and migrates it to the latest migration.
	/// </summary>
	/// <returns>
	///		A task that completes when the database is migrated.
	/// </returns>
	public async ValueTask InitializeAsync()
	{
		_database = await SqlServerTestDatabase.CreateAsync(TestContext.Current.CancellationToken);

		await using var context = _database.CreateContext();

		await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
	}

	/// <summary>
	///		Drops this test's database.
	/// </summary>
	/// <returns>
	///		A task that completes when the database is gone.
	/// </returns>
	public async ValueTask DisposeAsync()
	{
		if (_database is not null)
		{
			await _database.DisposeAsync();
		}

		GC.SuppressFinalize(this);
	}

	[Fact]
	public async Task SaveChangesAsync_WithCustomExercise_ReadsBackEveryFieldInANewContext()
	{
		// Arrange
		var exercise = Exercise.CreateCustom(
			"owner-subject",
			"  Cable Fly  ",
			["chest"],
			["shoulders", "triceps"],
			["Stand between the pulleys.", "Bring the handles together."]);

		// Act
		await using (var context = Database.CreateContext())
		{
			context.Exercises.Add(exercise);

			await context.SaveChangesAsync(TestContext.Current.CancellationToken);
		}

		// Assert
		await using var readContext = Database.CreateContext();

		var read = await readContext.Exercises
			.AsNoTracking()
			.SingleAsync(
				stored =>
					stored.Id == exercise.Id,
				TestContext.Current.CancellationToken);

		read.Should().BeEquivalentTo(exercise);
		read.SourceId.Should().BeNull();
		read.OwnerSubject.Should().Be("owner-subject");
		read.Name.Should().Be("Cable Fly");
		read.UpdatedAt.Should().BeNull();
	}

	[Fact]
	public async Task SaveChangesAsync_AfterUpdate_StoresTheNewFieldsAndTheUpdateTime()
	{
		// Arrange
		var exercise = Exercise.CreateCustom(
			"owner-subject",
			"Cable Fly",
			[],
			[],
			[]);

		await using (var context = Database.CreateContext())
		{
			context.Exercises.Add(exercise);

			await context.SaveChangesAsync(TestContext.Current.CancellationToken);
		}

		// Act
		await using (var context = Database.CreateContext())
		{
			var tracked = await context.Exercises.SingleAsync(
				stored =>
					stored.Id == exercise.Id,
				TestContext.Current.CancellationToken);

			tracked.Update(
				"Low Cable Fly",
				["chest"],
				["shoulders"],
				["Set the pulleys low."]);

			await context.SaveChangesAsync(TestContext.Current.CancellationToken);
		}

		// Assert
		var stored = (await ExerciseTable.ReadStoredAsync(
				Database.ConnectionString,
				TestContext.Current.CancellationToken))
			.Single(row =>
				row.Id == exercise.Id);

		stored.Name.Should().Be("Low Cable Fly");
		stored.PrimaryMuscles.Should().Be("[\"chest\"]");
		stored.SecondaryMuscles.Should().Be("[\"shoulders\"]");
		stored.Instructions.Should().Be("[\"Set the pulleys low.\"]");
		stored.OwnerSubject.Should().Be("owner-subject");
		stored.SourceId.Should().BeNull();
		stored.CreatedAt.Should().Be(exercise.CreatedAt);
		stored.UpdatedAt.Should().NotBeNull();
	}
}
