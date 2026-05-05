using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileVault.Data.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            _ = migrationBuilder.CreateTable(
                name: "ScanJobs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    StartPath = table.Column<string>(type: "TEXT", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    TotalFilesFound = table.Column<int>(type: "INTEGER", nullable: false),
                    IsRecursive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    _ = table.PrimaryKey("PK_ScanJobs", x => x.Id);
                });

            _ = migrationBuilder.CreateTable(
                name: "FileEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FullPath = table.Column<string>(type: "TEXT", nullable: false),
                    FileName = table.Column<string>(type: "TEXT", nullable: false),
                    FileType = table.Column<string>(type: "TEXT", nullable: false),
                    SizeBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    DiscoveredAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastModified = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsCloudFile = table.Column<bool>(type: "INTEGER", nullable: false),
                    CloudProvider = table.Column<string>(type: "TEXT", nullable: true),
                    IsOnDisk = table.Column<bool>(type: "INTEGER", nullable: false),
                    DirectoryPath = table.Column<string>(type: "TEXT", nullable: false),
                    ScanJobId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    _ = table.PrimaryKey("PK_FileEntries", x => x.Id);
                    _ = table.ForeignKey(
                        name: "FK_FileEntries_ScanJobs_ScanJobId",
                        column: x => x.ScanJobId,
                        principalTable: "ScanJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            _ = migrationBuilder.CreateTable(
                name: "FileAnalyses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FileEntryId = table.Column<int>(type: "INTEGER", nullable: false),
                    AnalysisType = table.Column<string>(type: "TEXT", nullable: false),
                    Result = table.Column<string>(type: "TEXT", nullable: false),
                    AnalyzedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    _ = table.PrimaryKey("PK_FileAnalyses", x => x.Id);
                    _ = table.ForeignKey(
                        name: "FK_FileAnalyses_FileEntries_FileEntryId",
                        column: x => x.FileEntryId,
                        principalTable: "FileEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            _ = migrationBuilder.CreateIndex(
                name: "IX_FileAnalyses_FileEntryId",
                table: "FileAnalyses",
                column: "FileEntryId");

            _ = migrationBuilder.CreateIndex(
                name: "IX_FileEntries_ScanJobId",
                table: "FileEntries",
                column: "ScanJobId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            _ = migrationBuilder.DropTable(
                name: "FileAnalyses");

            _ = migrationBuilder.DropTable(
                name: "FileEntries");

            _ = migrationBuilder.DropTable(
                name: "ScanJobs");
        }
    }
}
