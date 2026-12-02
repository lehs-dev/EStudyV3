"""M0 -> UC01 upgrade fixture (isolated DB only; no production data)."""
import argparse
import os
import socket
import subprocess

from m0_workflow import ROOT, Session, require_isolated_db, run_api
from uc01_registration import credentials, register, assert_learner, sql
from http import HTTPStatus

LEARNER = "11111111-1111-4111-8111-111111111111"
CREATOR = "22222222-2222-4222-8222-222222222222"
USER = "33333333-3333-4333-8333-333333333333"


def migrate(target=None):
    command = ["dotnet", "ef", "database", "update"]
    if target:
        command.append(target)
    subprocess.run(command + ["--project", "src/EStudy.Infrastructure", "--startup-project",
        "src/EStudy.Api", "--context", "StudyDbContext", "--configuration", "Release", "--no-build"],
        cwd=ROOT, check=True, timeout=90)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    if not __debug__ or not os.environ.get("ConnectionStrings__StudyDb"):
        raise SystemExit("Use an isolated M0 test database.")
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development"}
    require_isolated_db(env, opts.database)
    # Only target an empty, isolated database; no downgrade or deletion.
    migrate("20261202185543_InitialCreate")
    sql(opts.sql_container, opts.database, f"""
        IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) OR EXISTS (SELECT 1 FROM dbo.AspNetRoles)
            THROW 51000, 'Upgrade fixture requires empty M0 data.', 1;
        INSERT dbo.AspNetRoles (Id,Name,NormalizedName,ConcurrencyStamp) VALUES
            ('{LEARNER}','Learner','LEARNER','legacy-learner-stamp'),
            ('{CREATOR}','Creator','CREATOR','legacy-creator-stamp');
        INSERT dbo.AspNetUsers (Id,UserName,NormalizedUserName,Email,NormalizedEmail,EmailConfirmed,
            PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount,SecurityStamp,ConcurrencyStamp)
            VALUES ('{USER}','legacy@example.test','LEGACY@EXAMPLE.TEST','legacy@example.test',
                'LEGACY@EXAMPLE.TEST',1,0,0,1,0,'legacy-security','legacy-user-stamp');
        INSERT dbo.AspNetUserRoles (UserId,RoleId) VALUES ('{USER}','{LEARNER}'),('{USER}','{CREATOR}');
        INSERT dbo.AspNetRoleClaims (RoleId,ClaimType,ClaimValue) VALUES ('{CREATOR}','permission','content.create');
        INSERT dbo.AspNetUserClaims (UserId,ClaimType,ClaimValue) VALUES ('{USER}','fixture','preserve');
    """)
    migrate()
    sql(opts.sql_container, opts.database, f"""
        IF (SELECT COUNT(*) FROM dbo.AspNetRoles) <> 2
            THROW 51001, 'Role count changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Id='{LEARNER}' AND Name='Learner'
            AND NormalizedName='LEARNER' AND ConcurrencyStamp='legacy-learner-stamp')
            THROW 51002, 'Existing Learner role changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Id='{CREATOR}' AND ConcurrencyStamp='legacy-creator-stamp')
            THROW 51003, 'Existing Creator role changed.', 1;
        IF (SELECT COUNT(*) FROM dbo.AspNetUserRoles WHERE UserId='{USER}' AND RoleId IN ('{LEARNER}','{CREATOR}')) <> 2
            OR (SELECT COUNT(*) FROM dbo.AspNetUserRoles) <> 2
            THROW 51004, 'Membership changed.', 1;
        IF (SELECT COUNT(*) FROM dbo.AspNetRoleClaims) <> 1 OR NOT EXISTS (
            SELECT 1 FROM dbo.AspNetRoleClaims WHERE RoleId='{CREATOR}' AND ClaimType='permission' AND ClaimValue='content.create')
            THROW 51005, 'Role permissions changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE Id='{USER}' AND EmailConfirmed=1
            AND SecurityStamp='legacy-security' AND ConcurrencyStamp='legacy-user-stamp')
            THROW 51006, 'Existing user changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUserClaims WHERE UserId='{USER}' AND ClaimType='fixture' AND ClaimValue='preserve')
            THROW 51007, 'User claims changed.', 1;
    """)
    with socket.socket() as address:
        address.bind(("127.0.0.1", 0))
        url = f"http://127.0.0.1:{address.getsockname()[1]}"
    with run_api(url, env):
        login = credentials()
        register(Session(url), login)
        assert_learner(opts.sql_container, opts.database, login["email"], None)
        sql(opts.sql_container, opts.database, f"""
            IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles m JOIN dbo.AspNetUsers u ON m.UserId=u.Id
                WHERE m.RoleId='{LEARNER}' AND u.NormalizedEmail='{login["email"].upper()}')
                THROW 51008, 'Registration did not reuse existing Learner role.', 1;
            INSERT dbo.AspNetRoleClaims (RoleId,ClaimType,ClaimValue) VALUES ('{LEARNER}','permission','content.create');
        """)
        rejected = credentials()
        Session(url).post("/auth/register", rejected | {"confirmPassword": rejected["password"]},
            HTTPStatus.INTERNAL_SERVER_ERROR)
        sql(opts.sql_container, opts.database, f"""
            IF EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE NormalizedEmail='{rejected["email"].upper()}')
                THROW 51009, 'Unsafe role assigned to a new user.', 1;
            IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoleClaims WHERE RoleId='{LEARNER}'
                AND ClaimType='permission' AND ClaimValue='content.create')
                THROW 51010, 'Existing role claim was unexpectedly removed.', 1;
        """)
    print("PASS: M0 upgrade preserved role IDs, membership, permissions and user claims; registration reuses safe Learner and rejects unsafe role")


if __name__ == "__main__":
    main()
