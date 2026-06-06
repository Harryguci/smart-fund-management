#!/usr/bin/env python3
"""Apply InvestorFaceCredentials migration on IM VPS Postgres."""

from __future__ import annotations

import os
import sys
import tempfile

import paramiko

HOST = os.environ.get("IM_VPS_HOST", "157.245.48.34")
USER = os.environ.get("VPS_USER", "root")
PASSWORD = os.environ.get("VPS_PASSWORD", "")

SQL = """
CREATE TABLE IF NOT EXISTS "InvestorFaceCredentials" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "FaceTemplate" bytea NOT NULL,
    "SourceRegistrationSessionId" uuid NOT NULL,
    "EnrolledAt" timestamp without time zone NOT NULL,
    "LastUsedAt" timestamp without time zone NULL,
    "IsActive" boolean NOT NULL,
    "ExtraProperties" text NOT NULL DEFAULT '{}',
    "ConcurrencyStamp" character varying(40) NOT NULL DEFAULT '',
    "CreationTime" timestamp without time zone NOT NULL DEFAULT NOW(),
    "CreatorId" uuid NULL,
    "LastModificationTime" timestamp without time zone NULL,
    "LastModifierId" uuid NULL,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid NULL,
    "DeletionTime" timestamp without time zone NULL,
    CONSTRAINT "PK_InvestorFaceCredentials" PRIMARY KEY ("Id")
);

CREATE INDEX IF NOT EXISTS "IX_InvestorFaceCredentials_UserId"
    ON "InvestorFaceCredentials" ("UserId") WHERE "IsActive" = true;

CREATE TABLE IF NOT EXISTS "FaceLoginAttempts" (
    "Id" uuid NOT NULL,
    "UserId" uuid NULL,
    "UserNameNormalized" character varying(256) NOT NULL,
    "Succeeded" boolean NOT NULL,
    "SimilarityScore" real NULL,
    "ClientIp" character varying(64) NULL,
    "CreationTime" timestamp without time zone NOT NULL DEFAULT NOW(),
    "CreatorId" uuid NULL,
    CONSTRAINT "PK_FaceLoginAttempts" PRIMARY KEY ("Id")
);

CREATE INDEX IF NOT EXISTS "IX_FaceLoginAttempts_UserNameNormalized_CreationTime"
    ON "FaceLoginAttempts" ("UserNameNormalized", "CreationTime");
"""


def main() -> int:
    if not PASSWORD:
        print("Set VPS_PASSWORD", file=sys.stderr)
        return 1

    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASSWORD, timeout=20, allow_agent=False, look_for_keys=False)

    with tempfile.NamedTemporaryFile("w", suffix=".sql", delete=False, encoding="utf-8") as tmp:
        tmp.write(SQL)
        local_path = tmp.name

    remote_path = "/tmp/sfms-ekyc-face-login-migration.sql"
    sftp = client.open_sftp()
    try:
        sftp.put(local_path, remote_path)
    finally:
        sftp.close()
        os.unlink(local_path)

    cmd = f"docker cp {remote_path} sfms-postgres:/tmp/face-login-migration.sql && docker exec sfms-postgres psql -U sfms -d sfms_ekyc -P pager=off -f /tmp/face-login-migration.sql"
    print(f"$ {cmd}")
    _, stdout, stderr = client.exec_command(cmd, timeout=60)
    print((stdout.read() + stderr.read()).decode())
    print("exit", stdout.channel.recv_exit_status())
    client.close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
