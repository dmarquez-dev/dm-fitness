using DMFitness.Domain.Entities.Exercise;
using DMFitness.Domain.Policies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DMFitness.Infrastructure.Persistence.Configurations;

/// <summary>
///		Maps <see cref="Exercise"/> to the table "Exercises", which holds the catalog rows and every user's custom rows.
///		Every key and index is named explicitly, so a failure message identifies it.
/// </summary>
internal sealed class ExerciseConfiguration
	: IEntityTypeConfiguration<Exercise>
{
	// Compares exactly, letter case included, because a "sub" is an opaque identifier.
	private const string OwnerSubjectCollation = "Latin1_General_100_BIN2";

	// Case-insensitive and accent-sensitive for every script, so search and one owner's name uniqueness ignore letter case only.
	private const string NameCollation = "Latin1_General_100_CI_AS_SC";

	private const int SourceIdMaxLength = 100;

	private const int AttributeMaxLength = 50;

	/// <summary>
	///		Configures the table, its primary key, its column shapes and its three indexes.
	/// </summary>
	/// <param name="builder">
	///		The builder for the <see cref="Exercise"/> entity type.
	/// </param>
	public void Configure(EntityTypeBuilder<Exercise> builder)
	{
		builder.ToTable("Exercises");

		builder
			.HasKey(exercise =>
				exercise.Id)
			.HasName("PK_Exercises");

		// Null for a custom exercise.
		builder
			.Property(exercise =>
				exercise.SourceId)
			.HasMaxLength(SourceIdMaxLength);

		// Null for a catalog exercise.
		builder
			.Property(exercise =>
				exercise.OwnerSubject)
			.HasMaxLength(ExercisePolicy.OwnerSubjectMaxLength)
			.UseCollation(OwnerSubjectCollation);

		builder
			.Property(exercise =>
				exercise.Name)
			.HasMaxLength(ExercisePolicy.NameMaxLength)
			.UseCollation(NameCollation)
			.IsRequired();

		builder
			.Property(exercise =>
				exercise.Force)
			.HasMaxLength(AttributeMaxLength);

		builder
			.Property(exercise =>
				exercise.Level)
			.HasMaxLength(AttributeMaxLength)
			.IsRequired();

		builder
			.Property(exercise =>
				exercise.Mechanic)
			.HasMaxLength(AttributeMaxLength);

		builder
			.Property(exercise =>
				exercise.Equipment)
			.HasMaxLength(AttributeMaxLength);

		builder
			.Property(exercise =>
				exercise.Category)
			.HasMaxLength(AttributeMaxLength)
			.IsRequired();

		builder
			.PrimitiveCollection(exercise =>
				exercise.PrimaryMuscles)
			.IsRequired();

		builder
			.PrimitiveCollection(exercise =>
				exercise.SecondaryMuscles)
			.IsRequired();

		builder
			.PrimitiveCollection(exercise =>
				exercise.Instructions)
			.IsRequired();

		// The seeder matches records to rows by SourceId, so its uniqueness among catalog rows is a constraint.
		builder
			.HasIndex(exercise =>
				exercise.SourceId)
			.HasDatabaseName("IX_Exercises_SourceId")
			.HasFilter("[SourceId] IS NOT NULL")
			.IsUnique();

		// One owner's names are unique ignoring letter case, through Name's collation.
		builder
			.HasIndex(exercise =>
				new
				{
					exercise.OwnerSubject,
					exercise.Name
				})
			.HasDatabaseName("IX_Exercises_OwnerSubject_Name")
			.HasFilter("[OwnerSubject] IS NOT NULL")
			.IsUnique();

		// Serves the list query, catalog rows plus one owner's rows ordered by Name then Id: the clustered key Id
		// follows Name in every nonclustered index, and the included OwnerSubject tests the owner without a lookup.
		builder
			.HasIndex(exercise =>
				exercise.Name)
			.HasDatabaseName("IX_Exercises_Name")
			.IncludeProperties(exercise =>
				exercise.OwnerSubject);
	}
}
