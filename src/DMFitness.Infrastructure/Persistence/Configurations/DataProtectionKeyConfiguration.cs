using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DMFitness.Infrastructure.Persistence.Configurations;

/// <summary>
///		Maps <see cref="DataProtectionKey"/> to the table "DataProtectionKeys", with its primary key named explicitly.
/// </summary>
internal sealed class DataProtectionKeyConfiguration
	: IEntityTypeConfiguration<DataProtectionKey>
{
	/// <summary>
	///		Configures the table and its primary key.
	/// </summary>
	/// <param name="builder">
	///		The builder for the <see cref="DataProtectionKey"/> entity type.
	/// </param>
	public void Configure(EntityTypeBuilder<DataProtectionKey> builder)
	{
		builder.ToTable("DataProtectionKeys");

		builder
			.HasKey(key =>
				key.Id)
			.HasName("PK_DataProtectionKeys");
	}
}
