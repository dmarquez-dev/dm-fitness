using DMFitness.Domain.Entities.Exercise;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DMFitness.Infrastructure.Persistence.Configurations;

/// <summary>
///		Maps <see cref="Exercise"/> to the table "Exercises".
///		Every key and index is named explicitly, so a failure message identifies it.
/// </summary>
internal sealed class ExerciseConfiguration
	: IEntityTypeConfiguration<Exercise>
{
	private const int SourceIdMaxLength = 100;

	private const int NameMaxLength = 100;

	private const int AttributeMaxLength = 50;

	/// <summary>
	///		Configures the table, its primary key, its column shapes and its two indexes.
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

		builder
			.Property(exercise =>
				exercise.SourceId)
			.HasMaxLength(SourceIdMaxLength)
			.IsRequired();

		builder
			.Property(exercise =>
				exercise.Name)
			.HasMaxLength(NameMaxLength)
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

		// The seeder matches records to rows by SourceId, so its uniqueness is a constraint.
		builder
			.HasIndex(exercise =>
				exercise.SourceId)
			.HasDatabaseName("IX_Exercises_SourceId")
			.IsUnique();

		// Serves the list query's ORDER BY Name.
		builder
			.HasIndex(exercise =>
				exercise.Name)
			.HasDatabaseName("IX_Exercises_Name");
	}
}
