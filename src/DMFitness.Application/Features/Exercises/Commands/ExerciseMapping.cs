using DMFitness.Application.Features.Exercises.DTOs;
using DMFitness.Domain.Entities.Exercise;

namespace DMFitness.Application.Features.Exercises.Commands;

/// <summary>
///		Maps exercise entities and command input to the shapes the exercise commands return and pass to the domain.
/// </summary>
internal static class ExerciseMapping
{
	/// <summary>
	///		Maps an exercise to the detail the commands return, the same shape the read side returns.
	/// </summary>
	/// <param name="exercise">
	///		The exercise to map.
	/// </param>
	/// <returns>
	///		The exercise's detail, whose IsCustom is true exactly when the exercise has an owner.
	/// </returns>
	public static ExerciseDto ToDto(this Exercise exercise) =>
		new(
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
			exercise.OwnerSubject is not null);

	/// <summary>
	///		Copies an optional list of the request into the list the domain stores, treating null as the empty list.
	/// </summary>
	/// <param name="values">
	///		The list as the request supplied it, or null when it was absent.
	/// </param>
	/// <returns>
	///		A new list holding the same elements in the same order.
	/// </returns>
	public static IReadOnlyList<string> ToStoredList(this IReadOnlyList<string?>? values)
	{
		if (values is null)
		{
			return [];
		}

		// The validator has rejected a null element before a handler runs; should one still arrive, the
		// domain's own policy check rejects it with a DomainException, so it is never stored.
		return
		[
			.. values.Select(value =>
				value!)
		];
	}
}
