using DMFitness.Domain.Entities.UserSettings;
using DMFitness.Domain.Policies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DMFitness.Infrastructure.Persistence.Configurations;

/// <summary>
///		Maps <see cref="UserSettings"/> to the table "UserSettings", which holds one row per user who has saved a setting.
///		Every key, index and constraint is named explicitly, so a failure message identifies it.
/// </summary>
internal sealed class UserSettingsConfiguration
	: IEntityTypeConfiguration<UserSettings>
{
	// Compares exactly, letter case included: a "sub" is an opaque identifier, and the weight unit
	// check constraint must reject "KG" whatever the database's default collation is.
	private const string BinaryCollation = "Latin1_General_100_BIN2";

	private const int WeightUnitMaxLength = 2;

	/// <summary>
	///		Configures the table, its primary key, its column shapes, its unique owner index and its weight unit check constraint.
	/// </summary>
	/// <param name="builder">
	///		The builder for the <see cref="UserSettings"/> entity type.
	/// </param>
	public void Configure(EntityTypeBuilder<UserSettings> builder)
	{
		// The stored units are the symbols of WeightUnits.All.
		builder.ToTable(
			"UserSettings",
			table =>
				table.HasCheckConstraint(
					"CK_UserSettings_WeightUnit",
					"[WeightUnit] IN (N'kg', N'lb')"));

		builder
			.HasKey(settings =>
				settings.Id)
			.HasName("PK_UserSettings");

		builder
			.Property(settings =>
				settings.OwnerSubject)
			.HasMaxLength(UserSettingsPolicy.OwnerSubjectMaxLength)
			.UseCollation(BinaryCollation)
			.IsRequired();

		builder
			.Property(settings =>
				settings.WeightUnit)
			.HasMaxLength(WeightUnitMaxLength)
			.UseCollation(BinaryCollation)
			.IsRequired();

		// One row per user, enforced by the database; it also serves every read, which is by owner.
		builder
			.HasIndex(settings =>
				settings.OwnerSubject)
			.HasDatabaseName("IX_UserSettings_OwnerSubject")
			.IsUnique();
	}
}
