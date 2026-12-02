using EStudy.Domain.Content;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

public sealed class StudyDbContext(DbContextOptions<StudyDbContext> options)
    : IdentityDbContext<IdentityUser<Guid>, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<CourseVersion> CourseVersions => Set<CourseVersion>();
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

        builder.Entity<CourseVersion>(b =>
        {
            b.ToTable("CourseVersions", "content"); b.HasKey(c => c.Id);
            b.Property(c => c.Id).ValueGeneratedNever();
            b.Property(c => c.Title).IsRequired().HasMaxLength(160);
            b.Property(c => c.Level).HasConversion<string>().HasMaxLength(8);
            b.Property(c => c.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(c => c.ReviewNote).HasMaxLength(2000);
            b.Property(c => c.Revision).IsConcurrencyToken();
            b.HasIndex(c => new { c.CourseId, c.Number }).IsUnique();
            b.HasIndex(c => new { c.Status, c.PublishedAt });
            b.HasIndex(c => c.AuthorId);
            b.HasMany(c => c.Lessons).WithOne().HasForeignKey("CourseVersionId").IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(c => c.Lessons).HasField("_lessons").UsePropertyAccessMode(PropertyAccessMode.Field);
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
