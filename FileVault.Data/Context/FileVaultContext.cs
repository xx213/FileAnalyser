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
            options.UseSqlite("Data Source=FileVault.db");
        }
    }

    /// <summary>
    /// Configures entity relationships and constraints using Fluent API.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure ScanJob entity
        modelBuilder.Entity<ScanJob>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.StartPath).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.StartedAt).IsRequired();
        });

        // Configure FileEntry entity
        modelBuilder.Entity<FileEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FullPath).IsRequired();
            entity.Property(e => e.FileName).IsRequired();
            entity.Property(e => e.DirectoryPath).IsRequired();

            // Foreign key relationship to ScanJob
            entity.HasOne(e => e.ScanJob)
                .WithMany(s => s.FileEntries)
                .HasForeignKey(e => e.ScanJobId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure FileAnalysis entity
        modelBuilder.Entity<FileAnalysis>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AnalysisType).IsRequired();
            entity.Property(e => e.Result).IsRequired();

            // Foreign key relationship to FileEntry
            entity.HasOne(e => e.FileEntry)
                .WithMany(f => f.Analyses)
                .HasForeignKey(e => e.FileEntryId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
