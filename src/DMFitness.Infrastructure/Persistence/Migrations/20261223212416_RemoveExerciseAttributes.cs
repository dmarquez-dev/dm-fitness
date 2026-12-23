using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DMFitness.Infrastructure.Persistence.Migrations
{
    /// <summary>
    ///		Reduces dbo.Exercises to a name, instructions, primary muscles and secondary muscles: Up drops the Force, Level, Mechanic, Equipment and Category columns, and every value they hold with them.
    ///		No other column, index, key or constraint changes, and no remaining value changes.
    ///		Down re-adds the five columns as nvarchar(50), with Level and Category required, but cannot restore the dropped values: Force, Mechanic and Equipment come back null and Level and Category empty on every row.
    ///		Down is otherwise reversible, and leaves no default constraint on the table.
    /// </summary>
    public partial class RemoveExerciseAttributes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Category",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "Equipment",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "Force",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "Mechanic",
                table: "Exercises");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The default only fills existing rows; leaving it would keep a constraint with a system-generated name, so it is dropped at once.
            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Exercises",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Category",
                table: "Exercises",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldDefaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Equipment",
                table: "Exercises",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Force",
                table: "Exercises",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            // As for Category: the default fills existing rows and is then dropped.
            migrationBuilder.AddColumn<string>(
                name: "Level",
                table: "Exercises",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Level",
                table: "Exercises",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldDefaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Mechanic",
                table: "Exercises",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }
    }
}
