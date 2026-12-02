using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

public sealed class StudyDbContext(DbContextOptions<StudyDbContext> options)
    : IdentityDbContext<IdentityUser<Guid>, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<AccountState> AccountStates => Set<AccountState>();
    public DbSet<CourseVersion> CourseVersions => Set<CourseVersion>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<ContentBlock> ContentBlocks => Set<ContentBlock>();
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<IdentityUser<Guid>>()
            .HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasFilter("[NormalizedEmail] IS NOT NULL");

        builder.Entity<AccountState>(b =>
        {
            b.ToTable("AccountStates", "identity", t =>
            {
                t.HasCheckConstraint("CK_AccountStates_Kind", "[AccountKind] IN ('Learner','Teacher','Admin')");
                t.HasCheckConstraint("CK_AccountStates_Activation", "([ActivationState] = 'Active' AND [ActivatedAt] IS NOT NULL) OR ([ActivationState] = 'PendingActivation' AND [ActivatedAt] IS NULL)");
                t.HasCheckConstraint("CK_AccountStates_Suspension", "[IsSuspended] = 0 OR ([SuspendedAt] IS NOT NULL AND [Reason] IS NOT NULL)");
            });
            b.HasKey(s => s.UserId);
            b.Property(s => s.UserId).ValueGeneratedNever();
            b.Property(s => s.AccountKind).HasMaxLength(16).IsRequired();
            b.Property(s => s.ActivationState).HasMaxLength(24).IsRequired();
            b.Property(s => s.DisplayName).HasMaxLength(40);
            b.Property(s => s.Reason).HasMaxLength(1000);
            b.Property(s => s.Rev).IsConcurrencyToken();
            b.HasOne<IdentityUser<Guid>>().WithOne().HasForeignKey<AccountState>(s => s.UserId).OnDelete(DeleteBehavior.NoAction);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(s => s.SuspendedBy).OnDelete(DeleteBehavior.NoAction);
        });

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
            // One cascade path to Lessons only (CourseVersions → Sections →
            // Lessons): the direct CourseVersions → Lessons FK must not
            // cascade, or SQL Server rejects the migration with error 1785
            // (multiple cascade paths). Deletes still reach Lessons through
            // Sections; this FK only keeps the flat Lessons navigation.
            b.HasMany(c => c.Lessons).WithOne().HasForeignKey("CourseVersionId").IsRequired().OnDelete(DeleteBehavior.NoAction);
            b.Navigation(c => c.Lessons).HasField("_lessons").UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(c => c.Sections).WithOne().HasForeignKey("CourseVersionId").IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(c => c.Sections).HasField("_sections").UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(c => c.Topics).WithMany().UsingEntity<Dictionary<string, object>>(
                "VersionTopics",
                j => j.HasOne<Topic>().WithMany().HasForeignKey("TopicId"),
                j => j.HasOne<CourseVersion>().WithMany().HasForeignKey("CourseVersionId"),
                j => { j.ToTable("VersionTopics", "content"); j.HasKey("CourseVersionId", "TopicId"); });
            b.Navigation(c => c.Topics).HasField("_topics").UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Entity<Section>(b =>
        {
            b.ToTable("Sections", "content", t => t.HasCheckConstraint("CK_Sections_Position", "[Position] >= 1")); b.HasKey(s => s.Id); b.Property(s => s.Id).ValueGeneratedNever();
            b.Property(s => s.Title).HasMaxLength(160).IsRequired();
            b.Property(s => s.Objective).HasMaxLength(1000);
            b.Property(s => s.IsDefault).IsRequired();
            b.HasIndex("CourseVersionId", nameof(Section.Position)).IsUnique();
            b.HasMany(s => s.Lessons).WithOne().HasForeignKey(l => l.SectionId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(s => s.Lessons).HasField("_lessons").UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Entity<Lesson>(b =>
        {
            b.ToTable("Lessons", "content", t => t.HasCheckConstraint("CK_Lessons_Position", "[Position] >= 1")); b.HasKey(l => l.Id); b.Property(l => l.Id).ValueGeneratedNever();
            b.Property(l => l.Title).HasMaxLength(160).IsRequired();
            b.HasIndex(nameof(Lesson.SectionId), nameof(Lesson.Position)).IsUnique();
            // A lesson is an ordered list of blocks; the legacy single
            // Instruction column was replaced by instruction blocks (UC-20).
            b.HasMany(l => l.Blocks).WithOne().HasForeignKey(x => x.LessonId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(l => l.Blocks).HasField("_blocks").UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Entity<ContentBlock>(b =>
        {
            b.ToTable("ContentBlocks", "content", t => t.HasCheckConstraint("CK_ContentBlocks_Position", "[Position] >= 1")); b.HasKey(x => x.Id); b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Type).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.Payload).IsRequired();
            b.Property(x => x.SchemaVersion).HasMaxLength(32).IsRequired();
            b.HasIndex(nameof(ContentBlock.LessonId), nameof(ContentBlock.Position)).IsUnique();
            // One exercise per block at most (instruction blocks have none);
            // the Exercise row is the dependent and cascades with its block.
            b.HasOne(x => x.Exercise).WithOne().HasForeignKey<Exercise>(e => e.BlockId).OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Exercise);
        });
        builder.Entity<Exercise>(b =>
        {
            b.ToTable("Exercises", "content", t => t.HasCheckConstraint("CK_Exercises_MaxPoints", "[MaxPoints] BETWEEN 1 AND 100")); b.HasKey(e => e.Id); b.Property(e => e.Id).ValueGeneratedNever();
            b.Property(e => e.EvaluatorVersion).HasMaxLength(32).IsRequired();
            b.Property(e => e.AnswerJson).IsRequired();
            b.Property(e => e.Feedback).HasMaxLength(2000);
            b.Property(e => e.Required).IsRequired();
            b.Property(e => e.MaxPoints).IsRequired();
            b.HasIndex(e => e.BlockId).IsUnique();
        });
        // PR #3 dictionary: learning.Enrollments, UQ UserId+CourseVersionId.
        // FKs to the version and the Identity user match the target design.
        // Alternate key (Id, CourseVersionId) lets Sessions reference the
        // pinned version; CHECK pins Status to the three known values.
        builder.Entity<Enrollment>(b =>
        {
            b.ToTable("Enrollments", "learning", t => t.HasCheckConstraint("CK_Enrollments_Status", "[Status] IN ('Active', 'Withdrawn', 'Completed')"));
            b.HasKey(e => e.Id);
            b.HasAlternateKey(e => new { e.Id, e.CourseVersionId });
            b.Property(e => e.Id).ValueGeneratedNever();
            b.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(e => e.Revision).IsConcurrencyToken();
            b.HasOne<CourseVersion>().WithMany().HasForeignKey(e => e.CourseVersionId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(e => new { e.UserId, e.CourseVersionId }).IsUnique();
            b.HasIndex(e => new { e.UserId, e.Status, e.EnrolledAt });
        });
    }
}
