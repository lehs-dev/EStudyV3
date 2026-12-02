using EStudy.Domain.Content;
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
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<IdentityUser<Guid>>()
            .HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasFilter("[NormalizedEmail] IS NOT NULL");

        builder.Entity<IdentityRole<Guid>>().HasData(new IdentityRole<Guid>
        {
            Id = RegistrationAccess.LearnerRoleId, Name = "Learner", NormalizedName = "LEARNER",
            ConcurrencyStamp = "learner-role-v1"
        });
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
