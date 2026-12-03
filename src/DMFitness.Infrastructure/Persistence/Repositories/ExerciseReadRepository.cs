using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Features.Exercises.DTOs;
using DMFitness.Domain.Entities.Exercise;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Infrastructure.Persistence.Repositories;

/// <summary>
///		Reads the exercise catalog from SQL Server with untracked queries that filter, order, page and project in the database.
/// </summary>
/// <param name="dbContext">
///		The database context to query.
/// </param>
internal sealed class ExerciseReadRepository(
	FitnessDbContext dbContext)
		: IExerciseReadRepository
{
	/// <summary>
	///		Returns one page of the exercises matching every supplied criterion, ordered by name and then by id.
	///		Search is a literal, case-insensitive substring of the name; muscle matches the primary muscles only; equipment, level and category match by equality.
	/// </summary>
	/// <param name="criteria">
	///		The normalised filters and the 1-based page and page size.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The page of summaries, the requested page and page size, and the number of matching exercises.
	/// </returns>
	public async Task<ExercisePageDto> ListAsync(
		ExerciseListCriteria criteria,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(criteria);

		var query = Filter(
			dbContext.Exercises.AsNoTracking(),
			criteria);

		var totalCount = await query.CountAsync(cancellationToken);

		var items = await query
			.OrderBy(exercise =>
				exercise.Name)
			.ThenBy(exercise =>
				exercise.Id)
			.Skip((criteria.Page - 1) * criteria.PageSize)
			.Take(criteria.PageSize)
			.Select(exercise =>
				new ExerciseSummaryDto(
					exercise.Id,
					exercise.Name,
					exercise.Level,
					exercise.Category,
					exercise.Equipment,
					exercise.PrimaryMuscles))
			.ToListAsync(cancellationToken);

		return new ExercisePageDto(
			items,
			criteria.Page,
			criteria.PageSize,
			totalCount);
	}

	/// <summary>
	///		Returns the full detail of the exercise with the given id, or null when no exercise has it.
	/// </summary>
	/// <param name="id">
	///		The exercise's identifier.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The exercise's detail, or null.
	/// </returns>
	public Task<ExerciseDto?> GetByIdAsync(
		Guid id,
		CancellationToken cancellationToken)
	{
		return dbContext.Exercises
			.AsNoTracking()
			.Where(exercise =>
				exercise.Id == id)
			.Select(exercise =>
				new ExerciseDto(
					exercise.Id,
					exercise.Name,
					exercise.Force,
					exercise.Level,
					exercise.Mechanic,
					exercise.Equipment,
					exercise.PrimaryMuscles,
					exercise.SecondaryMuscles,
					exercise.Instructions,
					exercise.Category))
			.Cast<ExerciseDto?>()
			.FirstOrDefaultAsync(cancellationToken);
	}

	private static IQueryable<Exercise> Filter(
		IQueryable<Exercise> query,
		ExerciseListCriteria criteria)
	{
		if (criteria.Search is not null)
		{
			// EF Core sends the term as a parameter and escapes LIKE wildcards in it, so %, _ and [ match only themselves.
			// Lowering both sides makes the match case-insensitive whatever the column's collation.
			var search = criteria.Search.ToLowerInvariant();

			query = query.Where(exercise =>
				exercise.Name
					.ToLower()
					.Contains(search));
		}

		if (criteria.Muscle is not null)
		{
			var muscle = criteria.Muscle;

			query = query.Where(exercise =>
				exercise.PrimaryMuscles.Contains(muscle));
		}

		if (criteria.Equipment is not null)
		{
			var equipment = criteria.Equipment;

			query = query.Where(exercise =>
				exercise.Equipment == equipment);
		}

		if (criteria.Level is not null)
		{
			var level = criteria.Level;

			query = query.Where(exercise =>
				exercise.Level == level);
		}

		if (criteria.Category is not null)
		{
			var category = criteria.Category;

			query = query.Where(exercise =>
				exercise.Category == category);
		}

		return query;
	}
}
