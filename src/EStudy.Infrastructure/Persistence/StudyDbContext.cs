using EStudy.Domain.Content;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

public sealed class StudyDbContext(DbContextOptions<StudyDbContext> options)
    : IdentityDbContext<IdentityUser<Guid>, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<CourseVersion> CourseVersions => Set<CourseVersion>();
    public DbSet<Topic> Topics => Set<Topic>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<IdentityUser<Guid>>()
            .HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasFilter("[NormalizedEmail] IS NOT NULL");

        // Use Identity's 128-character key limit to stay within SQL Server's clustered key limit.
        builder.Entity<IdentityUserLogin<Guid>>(b =>
        {
            b.Property(login => login.LoginProvider).HasMaxLength(128);
            b.Property(login => login.ProviderKey).HasMaxLength(128);
        });
        builder.Entity<IdentityUserToken<Guid>>(b =>
        {
            b.Property(token => token.LoginProvider).HasMaxLength(128);
            b.Property(token => token.Name).HasMaxLength(128);
        });

        builder.Entity<Topic>(b =>
        {
            b.ToTable("Topics", "content"); b.HasKey(t => t.Id);
            b.Property(t => t.Id).ValueGeneratedNever();
            b.Property(t => t.Slug).IsRequired().HasMaxLength(160);
            b.Property(t => t.Name).IsRequired().HasMaxLength(160);
            b.HasIndex(t => t.Slug).IsUnique();
            // Seed data must match Topic.Catalogue exactly (same Guids/slugs/names).
            b.HasData(
                new { Id = Guid.Parse("574b9de6-8705-45dc-960b-5a1dc37002e2"), Slug = "grammar", Name = "Grammar" },
                new { Id = Guid.Parse("d175a7d4-748d-4498-bdbe-32062fbd1cd1"), Slug = "vocabulary", Name = "Vocabulary" },
                new { Id = Guid.Parse("318281e2-b1f3-464d-ba12-be2528166eeb"), Slug = "speaking", Name = "Speaking" },
                new { Id = Guid.Parse("54c48f70-02ba-49c2-b91d-5c09c2fbcecb"), Slug = "listening", Name = "Listening" },
                new { Id = Guid.Parse("24b888f2-9264-4885-87f5-d62b65d8d211"), Slug = "reading", Name = "Reading" },
                new { Id = Guid.Parse("fa8a39c3-8913-49f2-bf79-40e33befb347"), Slug = "writing", Name = "Writing" },
                new { Id = Guid.Parse("aec8acef-eafd-4dc4-a43a-b2f9057db846"), Slug = "pronunciation", Name = "Pronunciation" },
                new { Id = Guid.Parse("48bbe108-0f19-400d-81e6-db22a313c637"), Slug = "travel", Name = "Travel" });
        });
        builder.Entity<CourseVersion>(b =>
        {
            b.ToTable("CourseVersions", "content"); b.HasKey(c => c.Id);
            b.Property(c => c.Id).ValueGeneratedNever();
            b.Property(c => c.Title).IsRequired().HasMaxLength(160);
            b.Property(c => c.Level).HasConversion<string>().HasMaxLength(8);
            b.Property(c => c.Summary).HasMaxLength(2000);
            b.Property(c => c.Objective).HasMaxLength(1000);
            b.Property(c => c.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(c => c.ReviewNote).HasMaxLength(2000);
            b.Property(c => c.Revision).IsConcurrencyToken();
            b.HasIndex(c => new { c.CourseId, c.Number }).IsUnique();
            b.HasIndex(c => new { c.Status, c.PublishedAt });
            b.HasIndex(c => c.AuthorId);
            b.HasMany(c => c.Lessons).WithOne().HasForeignKey("CourseVersionId").IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(c => c.Lessons).HasField("_lessons").UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(c => c.Topics).WithMany().UsingEntity<Dictionary<string, object>>(
                "VersionTopics",
                j => j.HasOne<Topic>().WithMany().HasForeignKey("TopicId"),
                j => j.HasOne<CourseVersion>().WithMany().HasForeignKey("CourseVersionId"),
                j => { j.ToTable("VersionTopics", "content"); j.HasKey("CourseVersionId", "TopicId"); });
            b.Navigation(c => c.Topics).HasField("_topics").UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Entity<Lesson>(b =>
        {
            b.ToTable("Lessons", "content"); b.HasKey(l => l.Id); b.Property(l => l.Id).ValueGeneratedNever();
            b.Property(l => l.Title).HasMaxLength(160).IsRequired();
            b.Property(l => l.Instruction).HasMaxLength(4000).IsRequired();
            b.HasIndex("CourseVersionId", nameof(Lesson.Position)).IsUnique();
        });
    }
}
