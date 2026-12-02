"""Verify additive UC03 migration over populated UC19 baseline; new isolated test DB only."""
import argparse
import os
import re
import subprocess
from m0_workflow import ROOT, require_isolated_db
from uc01_registration import sql
from uuid import uuid4

BASELINE = "20261202223814_AddCourseSections"


def migrate(target=None):
    args = ["dotnet", "ef", "database", "update"]
    if target:
        args.append(target)
    subprocess.run(args + ["--project", "src/EStudy.Infrastructure", "--startup-project", "src/EStudy.Api",
                           "--context", "StudyDbContext", "--configuration", "Release", "--no-build"],
                   cwd=ROOT, check=True, timeout=90)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0[A-Za-z0-9_]+", opts.database):
        raise SystemExit("Use assertions and a fresh isolated EStudyM0 database.")
    require_isolated_db(os.environ, opts.database)
    sql(opts.sql_container, "master", f"IF DB_ID(N'{opts.database}') IS NOT NULL THROW 51000, 'Database already exists.', 1;")
    migrate(BASELINE)
    user, role, course, version, section, lesson, enrollment, revision = [str(uuid4()) for _ in range(8)]
    sql(opts.sql_container, opts.database, f"""
        INSERT dbo.AspNetUsers (Id,UserName,NormalizedUserName,Email,NormalizedEmail,EmailConfirmed,
            PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount,SecurityStamp,ConcurrencyStamp)
        VALUES ('{user}','legacy@example.test','LEGACY@EXAMPLE.TEST','legacy@example.test',
            'LEGACY@EXAMPLE.TEST',1,0,0,1,0,'legacy-security','legacy-concurrency');
        INSERT dbo.AspNetRoles (Id,Name,NormalizedName,ConcurrencyStamp)
        VALUES ('{role}','FixtureRole','FIXTUREROLE','legacy-role');
        INSERT dbo.AspNetUserRoles (UserId,RoleId) VALUES ('{user}','{role}');
        INSERT dbo.AspNetRoleClaims (RoleId,ClaimType,ClaimValue) VALUES ('{role}','permission','content.create');
        INSERT [identity].[AccountStates] (UserId,DisplayName,AccountKind,ActivationState,ActivatedAt,IsSuspended,Rev,UpdatedAt)
        VALUES ('{user}',N'Legacy alias','Learner','Active',SYSDATETIMEOFFSET(),0,'{revision}',SYSDATETIMEOFFSET());
        INSERT content.CourseVersions (Id,CourseId,AuthorId,Number,Title,Level,Status,PublishedAt,Revision)
        VALUES ('{version}','{course}','{user}',1,'Legacy course','A1','Published',SYSDATETIMEOFFSET(),'{revision}');
        INSERT content.Sections (Id,Title,Position,IsDefault,CourseVersionId)
        VALUES ('{section}','Legacy section',1,1,'{version}');
        INSERT content.Lessons (Id,Title,Instruction,Position,CourseVersionId,SectionId)
        VALUES ('{lesson}','Legacy lesson','Legacy instruction',1,'{version}','{section}');
        INSERT learning.Enrollments (Id,UserId,CourseVersionId,Status,EnrolledAt,Revision)
        VALUES ('{enrollment}','{user}','{version}','Active',SYSDATETIMEOFFSET(),'{revision}');
    """)
    migrate()
    sql(opts.sql_container, opts.database, f"""
        IF EXISTS (SELECT 1 FROM [identity].[LearningProfiles])
            THROW 51001, 'Upgrade invented profiles.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE Id='{user}' AND SecurityStamp='legacy-security'
            AND ConcurrencyStamp='legacy-concurrency' AND EmailConfirmed=1)
            THROW 51002, 'User changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles WHERE UserId='{user}' AND RoleId='{role}')
            OR NOT EXISTS (SELECT 1 FROM dbo.AspNetRoleClaims WHERE RoleId='{role}' AND ClaimType='permission' AND ClaimValue='content.create')
            THROW 51003, 'Membership or grants changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM [identity].[AccountStates] WHERE UserId='{user}' AND Rev='{revision}' AND DisplayName=N'Legacy alias')
            THROW 51004, 'Account state changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM content.CourseVersions WHERE Id='{version}' AND Revision='{revision}' AND Status='Published')
            OR NOT EXISTS (SELECT 1 FROM content.Sections WHERE Id='{section}' AND CourseVersionId='{version}' AND Position=1)
            OR NOT EXISTS (SELECT 1 FROM content.Lessons WHERE Id='{lesson}' AND SectionId='{section}' AND Instruction='Legacy instruction')
            OR NOT EXISTS (SELECT 1 FROM learning.Enrollments WHERE Id='{enrollment}' AND UserId='{user}'
                AND CourseVersionId='{version}' AND Status='Active' AND Revision='{revision}')
            THROW 51005, 'Published content or enrollment changed.', 1;
    """)
    print("PASS: UC19 populated database upgrade preserved account, grants, publication, section/lesson, enrollment and did not invent profiles")


if __name__ == "__main__":
    main()
