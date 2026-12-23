using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Features.Exercises.DTOs;
using DMFitness.Domain.Entities.Exercise;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Infrastructure.Persistence.Repositories;

/// <summary>
///		Reads the exercises one caller can see, the catalog and the caller's own custom exercises, from SQL Server with untracked queries that filter, order, page and project in the database.
/// </summary>
/// <param name="dbContext">
///		The database context to query.
/// </param>
internal sealed class ExerciseReadRepository(
	FitnessDbContext dbContext)
		: IExerciseReadRepository
{
	/// <summary>
	///		Returns one page of the exercises the caller can see that match the source and every supplied criterion, ordered by name and then by id.
	///		The source narrows the rows to the catalog and the caller's own, the catalog only, or the caller's own only; another user's rows are never read.
	///		Search is a literal substring of the name that ignores letter case through the Name column's collation; muscle matches the primary muscles only; equipment, level and category match by equality.
	/// </summary>
	/// <param name="criteria">
	///		The caller's owner subject, the source, the normalised filters and the 1-based page and page size.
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

		var visible = Visible(
			dbContext.Exercises.AsNoTracking(),
			criteria.OwnerSubject,
			criteria.Source);

		var query = Filter(
			visible,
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
					exercise.PrimaryMuscles,
					exercise.OwnerSubject != null))
			.ToListAsync(cancellationToken);

		return new ExercisePageDto(
			items,
			criteria.Page,
			criteria.PageSize,
			totalCount);
	}

	/// <summary>
	///		Returns the full detail of the catalog exercise or the caller's own custom exercise with the given id, or null when the caller can see none with it.
	/// </summary>
	/// <param name="id">
	///		The exercise's identifier.
	/// </param>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the caller.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The exercise's detail, or null.
	/// </returns>
	public Task<ExerciseDto?> GetByIdAsync(
		Guid id,
		string ownerSubject,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(ownerSubject);

		return Visible(
				dbContext.Exercises.AsNoTracking(),
				ownerSubject,
				ExerciseSource.All)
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
					exercise.Category,
					exercise.OwnerSubject != null))
			.Cast<ExerciseDto?>()
			.FirstOrDefaultAsync(cancellationToken);
	}

	/// <summary>
	///		Narrows the exercises to those the source selects among the ones the caller can see.
	/// </summary>
	/// <param name="query">
	///		The exercises to narrow.
	/// </param>
	/// <param name="ownerSubject">
	///		The DM Auth subject identifier ("sub") of the caller.
	/// </param>
	/// <param name="source">
	///		The catalog and the caller's own rows, the catalog rows only, or the caller's own rows only.
	/// </param>
	/// <returns>
	///		The narrowed query.
	/// </returns>
	private static IQueryable<Exercise> Visible(
		IQueryable<Exercise> query,
		string ownerSubject,
		ExerciseSource source)
	{
		return source switch
		{
			ExerciseSource.Catalog => query.Where(exercise =>
				exercise.OwnerSubject == null),
			ExerciseSource.Mine => query.Where(exercise =>
				exercise.OwnerSubject == ownerSubject),
			ExerciseSource.All => query.Where(exercise =>
				exercise.OwnerSubject == null
				|| exercise.OwnerSubject == ownerSubject),
			_ => throw new ArgumentOutOfRangeException(
				nameof(source),
				source,
				"The exercise source is not one of All, Catalog or Mine.")
		};
	}

	private static IQueryable<Exercise> Filter(
		IQueryable<Exercise> query,
		ExerciseListCriteria criteria)
	{
		if (criteria.Search is not null)
		{
			// EF Core sends the term as a parameter and escapes LIKE wildcards in it, so %, _ and [ match only themselves.
			// Neither side is case-folded: the Name column's case-insensitive, accent-sensitive collation decides the
			// comparison, for every script, and is the only place letter case is ignored.
			var search = criteria.Search;

			query = query.Where(exercise =>
				exercise.Name.Contains(search));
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
