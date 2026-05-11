using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileVault.Data.Migrations
{
    /// <inheritdoc />
    public partial class WidenIdsToLong : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Widen FileEntries.Id from INTEGER (int) to INTEGER (long / 64-bit)
            // SQLite uses dynamic typing so the column already stores 64-bit values;
            // we recreate the table to update the EF model metadata only.
            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "FileEntries",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER")
                .Annotation("Sqlite:Autoincrement", true)
                .OldAnnotation("Sqlite:Autoincrement", true);

            // Widen FileAnalyses.Id
            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "FileAnalyses",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER")
                .Annotation("Sqlite:Autoincrement", true)
                .OldAnnotation("Sqlite:Autoincrement", true);

            // Widen FileAnalyses.FileEntryId FK
            migrationBuilder.AlterColumn<long>(
                name: "FileEntryId",
                table: "FileAnalyses",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "Id",
                table: "FileEntries",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER")
                .Annotation("Sqlite:Autoincrement", true)
                .OldAnnotation("Sqlite:Autoincrement", true);

            migrationBuilder.AlterColumn<int>(
                name: "Id",
                table: "FileAnalyses",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER")
                .Annotation("Sqlite:Autoincrement", true)
                .OldAnnotation("Sqlite:Autoincrement", true);

            migrationBuilder.AlterColumn<int>(
                name: "FileEntryId",
                table: "FileAnalyses",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");
        }
    }
}
