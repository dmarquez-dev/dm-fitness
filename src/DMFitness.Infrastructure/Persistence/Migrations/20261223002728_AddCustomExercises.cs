using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DMFitness.Infrastructure.Persistence.Migrations
{
    /// <summary>
    ///		Lets dbo.Exercises hold custom exercises beside the catalog: it adds OwnerSubject and UpdatedAt, makes SourceId nullable and unique among catalog rows only,
    ///		gives Name a case-insensitive, accent-sensitive collation, makes one owner's names unique under it, and lets the Name index test the owner.
    ///		It changes shape only; no row's data changes.
    ///		Down is reversible only while no custom exercise exists, because the previous schema has no owner column and requires a SourceId; it refuses otherwise and changes nothing.
    /// </summary>
    public partial class AddCustomExercises : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Both indexes depend on columns this migration alters, so they are dropped first and recreated in their new shape.
            migrationBuilder.DropIndex(
                name: "IX_Exercises_Name",
                table: "Exercises");

            migrationBuilder.DropIndex(
                name: "IX_Exercises_SourceId",
                table: "Exercises");

            migrationBuilder.AlterColumn<string>(
                name: "SourceId",
                table: "Exercises",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Exercises",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                collation: "Latin1_General_100_CI_AS_SC",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AddColumn<string>(
                name: "OwnerSubject",
                table: "Exercises",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true,
                collation: "Latin1_General_100_BIN2");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAt",
                table: "Exercises",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_Name",
                table: "Exercises",
                column: "Name")
                .Annotation("SqlServer:Include", new[] { "OwnerSubject" });

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_OwnerSubject_Name",
                table: "Exercises",
                columns: new[] { "OwnerSubject", "Name" },
                unique: true,
                filter: "[OwnerSubject] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_SourceId",
                table: "Exercises",
                column: "SourceId",
                unique: true,
                filter: "[SourceId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Runs first, inside the migration's transaction, so a refusal leaves the schema and every row as they were.
            migrationBuilder.Sql(
                "IF EXISTS (SELECT 1 FROM [Exercises] WHERE [OwnerSubject] IS NOT NULL) "
                + "THROW 50000, N'AddCustomExercises cannot be reverted while dbo.Exercises holds custom exercises (rows whose OwnerSubject is not null), "
                + "because the previous schema has no owner column and requires a SourceId: custom exercises must be removed first.', 1;");

            migrationBuilder.DropIndex(
                name: "IX_Exercises_Name",
                table: "Exercises");

            migrationBuilder.DropIndex(
                name: "IX_Exercises_OwnerSubject_Name",
                table: "Exercises");

            migrationBuilder.DropIndex(
                name: "IX_Exercises_SourceId",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "OwnerSubject",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Exercises");

            // Every remaining row is a catalog row with a SourceId, so no default value is needed.
            migrationBuilder.AlterColumn<string>(
                name: "SourceId",
                table: "Exercises",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            // No collation restores the database default, which the column had before.
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Exercises",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldCollation: "Latin1_General_100_CI_AS_SC");

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_Name",
                table: "Exercises",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_SourceId",
                table: "Exercises",
                column: "SourceId",
                unique: true);
        }
    }
}
