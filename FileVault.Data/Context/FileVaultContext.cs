using FileVault.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace FileVault.Data.Context;

/// <summary>
/// Entity Framework Core DbContext for FileVault application.
/// Manages database operations for FileEntry, ScanJob, and FileAnalysis entities.
/// </summary>
public class FileVaultContext : DbContext
{
    /// <summary>Gets or sets the FileEntries table.</summary>
    public DbSet<FileEntry> FileEntries { get; set; } = null!;

    /// <summary>Gets or sets the ScanJobs table.</summary>
    public DbSet<ScanJob> ScanJobs { get; set; } = null!;

    /// <summary>Gets or sets the FileAnalyses table.</summary>
    public DbSet<FileAnalysis> FileAnalyses { get; set; } = null!;

    /// <summary>
    /// Initializes a new instance of the FileVaultContext class.
    /// </summary>
    public FileVaultContext()
    {
    }

    /// <summary>
    /// Initializes a new instance of the FileVaultContext class with DbContextOptions.
    /// </summary>
    public FileVaultContext(DbContextOptions<FileVaultContext> options) : base(options)
    {
    }

    /// <summary>
    /// Configures the database connection and model relationships.
    /// </summary>
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        // Only configure if not already configured (e.g., by dependency injection)
        if (!options.IsConfigured)
        {
            _ = options.UseSqlite("Data Source=FileVault.db");
        }
    }

    /// <summary>
    /// Configures entity relationships and constraints using Fluent API.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure ScanJob entity
        _ = modelBuilder.Entity<ScanJob>(entity =>
        {
            _ = entity.HasKey(e => e.Id);
            _ = entity.Property(e => e.StartPath).IsRequired();
            _ = entity.Property(e => e.Status).IsRequired();
            _ = entity.Property(e => e.StartedAt).IsRequired();
        });

        // Configure FileEntry entity
        _ = modelBuilder.Entity<FileEntry>(entity =>
        {
            _ = entity.HasKey(e => e.Id);
            _ = entity.Property(e => e.FullPath).IsRequired();
            _ = entity.Property(e => e.FileName).IsRequired();
            _ = entity.Property(e => e.DirectoryPath).IsRequired();

            // Foreign key relationship to ScanJob
            _ = entity.HasOne(e => e.ScanJob)
                .WithMany(s => s.FileEntries)
                .HasForeignKey(e => e.ScanJobId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure FileAnalysis entity
        _ = modelBuilder.Entity<FileAnalysis>(entity =>
        {
            _ = entity.HasKey(e => e.Id);
            _ = entity.Property(e => e.AnalysisType).IsRequired();
            _ = entity.Property(e => e.Result).IsRequired();

            // Foreign key relationship to FileEntry
            _ = entity.HasOne(e => e.FileEntry)
                .WithMany(f => f.Analyses)
                .HasForeignKey(e => e.FileEntryId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
