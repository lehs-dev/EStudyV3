using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class XpLedgerMapping
{
    public static void ConfigureXpLedger(this ModelBuilder builder)
    {
        builder.Entity<XpLedgerEntry>(b =>
        {
            b.ToTable("XpLedger", "engagement", table =>
            {
                table.HasCheckConstraint("CK_XpLedger_Source", """
                    (([Kind] = 'LessonCompleted' AND [Delta] = 20 OR [Kind] = 'LessonPerfect' AND [Delta] = 10)
                        AND [SessionId] IS NOT NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL)
                    OR ([Kind] = 'DueReview' AND [Delta] = 2 AND [SessionId] IS NULL AND [ReviewLogId] IS NOT NULL AND [StudyDayId] IS NULL)
                    OR ([Kind] = 'DailyGoal' AND [Delta] = 15 AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NOT NULL)
                    """);
                table.HasCheckConstraint("CK_XpLedger_Utc", "DATEPART(TZOFFSET, [OccurredAt]) = 0");
            });
            b.HasKey(entry => entry.Id);
            b.Property(entry => entry.Id).ValueGeneratedNever();
            b.Property(entry => entry.Kind).HasConversion<string>().HasMaxLength(32);
            b.Property(entry => entry.SourceKey).HasMaxLength(80).UseCollation("Latin1_General_100_BIN2");
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(entry => entry.LearnerId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<SessionCompletion>().WithMany().HasForeignKey(entry => entry.SessionId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ReviewLog>().WithMany().HasForeignKey(entry => entry.ReviewLogId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<StudyDay>().WithMany().HasForeignKey(entry => new { entry.LearnerId, entry.StudyDayId })
                .HasPrincipalKey(day => new { day.LearnerId, day.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(entry => new { entry.LearnerId, entry.SourceKey }).IsUnique();
            b.HasIndex(entry => new { entry.OccurredAt, entry.Id });
        });
    }
}
