using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DMFitness.Infrastructure.Persistence.Migrations
{
    /// <summary>
    ///		Up creates the dbo.UserSettings table, one row per user who has saved a weight unit, with its primary key, the unique index on OwnerSubject and the check constraint limiting WeightUnit to kg or lb.
    ///		No other table, column, index or data changes.
    ///		Down drops dbo.UserSettings together with every saved unit, so the migration is not fully reversible: re-applying Up recreates an empty table and does not restore the saved units, so every user reads as kg again.
    /// </summary>
    public partial class AddUserSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerSubject = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false, collation: "Latin1_General_100_BIN2"),
                    WeightUnit = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false, collation: "Latin1_General_100_BIN2"),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSettings", x => x.Id);
                    table.CheckConstraint("CK_UserSettings_WeightUnit", "[WeightUnit] IN (N'kg', N'lb')");
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserSettings_OwnerSubject",
                table: "UserSettings",
                column: "OwnerSubject",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserSettings");
        }
    }
}
