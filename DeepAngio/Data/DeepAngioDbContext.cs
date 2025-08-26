using Microsoft.EntityFrameworkCore;
using DeepAngio.Models;
using System.Text.Json;

namespace DeepAngio.Data
{
    public class DeepAngioDbContext : DbContext
    {
        public DeepAngioDbContext(DbContextOptions<DeepAngioDbContext> options) : base(options)
        {
        }

        public DbSet<Study> Studies { get; set; }
        public DbSet<Report> Reports { get; set; }
        public DbSet<Finding> Findings { get; set; }
        public DbSet<ClinicalRecommendation> ClinicalRecommendations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Study Configuration
            modelBuilder.Entity<Study>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasMaxLength(50);
                entity.Property(e => e.PatientId).HasMaxLength(100);
                entity.Property(e => e.PatientName).HasMaxLength(200);
                entity.Property(e => e.StudyDescription).HasMaxLength(500);
                entity.Property(e => e.Modality).HasMaxLength(10);
                entity.Property(e => e.InputPath).HasMaxLength(1000);
                entity.Property(e => e.OutputPath).HasMaxLength(1000);
                entity.Property(e => e.ErrorMessage).HasMaxLength(2000);

                // Convert List<string> to JSON for storage
                entity.Property(e => e.DicomFiles)
                    .HasConversion(
                        v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                        v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions)null) ?? new List<string>()
                    );

                // One-to-One relationship with Report
                entity.HasOne(e => e.Report)
                    .WithOne()
                    .HasForeignKey<Report>(r => r.StudyId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Report Configuration
            modelBuilder.Entity<Report>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasMaxLength(50);
                entity.Property(e => e.StudyId).HasMaxLength(50);
                entity.Property(e => e.OverallAssessment).HasMaxLength(2000);
                entity.Property(e => e.PdfPath).HasMaxLength(1000);
                entity.Property(e => e.ReviewNotes).HasMaxLength(2000);

                // Convert List<string> to JSON for storage
                entity.Property(e => e.ProcessedImages)
                    .HasConversion(
                        v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                        v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions)null) ?? new List<string>()
                    );

                entity.Property(e => e.SegmentationImages)
                    .HasConversion(
                        v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                        v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions)null) ?? new List<string>()
                    );

                // One-to-Many relationship with Findings
                entity.HasMany(e => e.Findings)
                    .WithOne()
                    .HasForeignKey("ReportId")
                    .OnDelete(DeleteBehavior.Cascade);

                // One-to-Many relationship with Recommendations
                entity.HasMany(e => e.Recommendations)
                    .WithOne()
                    .HasForeignKey("ReportId")
                    .OnDelete(DeleteBehavior.Cascade);

                // Store FlowMetrics as JSON
                entity.OwnsOne(e => e.FlowMetrics, fm =>
                {
                    fm.Property(f => f.Notes).HasMaxLength(1000);
                    
                    // Store VesselFlowData as JSON
                    fm.Property(f => f.VesselFlowData)
                        .HasConversion(
                            v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                            v => JsonSerializer.Deserialize<Dictionary<string, VesselFlowData>>(v, (JsonSerializerOptions)null) ?? new Dictionary<string, VesselFlowData>()
                        );
                });
            });

            // Finding Configuration
            modelBuilder.Entity<Finding>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasMaxLength(50);
                entity.Property(e => e.VesselName).HasMaxLength(100);
                entity.Property(e => e.Location).HasMaxLength(100);
                entity.Property(e => e.Description).HasMaxLength(1000);

                // Store LesionCoordinates as JSON
                entity.Property(e => e.LesionCoordinates)
                    .HasConversion(
                        v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                        v => JsonSerializer.Deserialize<List<Coordinate>>(v, (JsonSerializerOptions)null) ?? new List<Coordinate>()
                    );

                // Add foreign key for Report relationship
                entity.Property<string>("ReportId").HasMaxLength(50);
            });

            // ClinicalRecommendation Configuration
            modelBuilder.Entity<ClinicalRecommendation>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasMaxLength(50);
                entity.Property(e => e.Title).HasMaxLength(200);
                entity.Property(e => e.Description).HasMaxLength(2000);
                entity.Property(e => e.VesselName).HasMaxLength(100);
                entity.Property(e => e.Rationale).HasMaxLength(1000);
                entity.Property(e => e.GuidelineReference).HasMaxLength(500);

                // Store AlternativeOptions as JSON
                entity.Property(e => e.AlternativeOptions)
                    .HasConversion(
                        v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                        v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions)null) ?? new List<string>()
                    );

                // Add foreign key for Report relationship
                entity.Property<string>("ReportId").HasMaxLength(50);
            });

            // Indexes for better performance
            modelBuilder.Entity<Study>()
                .HasIndex(e => e.PatientId);

            modelBuilder.Entity<Study>()
                .HasIndex(e => e.CreatedAt);

            modelBuilder.Entity<Study>()
                .HasIndex(e => e.Status);

            modelBuilder.Entity<Report>()
                .HasIndex(e => e.StudyId);

            modelBuilder.Entity<Finding>()
                .HasIndex("ReportId");

            modelBuilder.Entity<ClinicalRecommendation>()
                .HasIndex("ReportId");
        }
    }
}
