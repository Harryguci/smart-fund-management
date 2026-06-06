#!/usr/bin/env python3
"""Backfill InvestorFaceCredentials from completed RegistrationSessions."""

from __future__ import annotations

import os
import sys
import tempfile
import uuid

import paramiko

HOST = os.environ.get("IM_VPS_HOST", "157.245.48.34")
USER = os.environ.get("VPS_USER", "root")
PASSWORD = os.environ.get("VPS_PASSWORD", "")
USERNAME = os.environ.get("INVESTOR_USERNAME", "")


def run(client: paramiko.SSHClient, cmd: str, timeout: int = 120) -> tuple[int, str]:
    print(f"\n$ {cmd[:240]}{'...' if len(cmd) > 240 else ''}")
    _, stdout, stderr = client.exec_command(cmd, timeout=timeout)
    text = (stdout.read() + stderr.read()).decode("utf-8", errors="replace").strip()
    code = stdout.channel.recv_exit_status()
    if text:
        print(text)
    print(f"[exit {code}]")
    return code, text


def main() -> int:
    if not PASSWORD:
        print("Set VPS_PASSWORD", file=sys.stderr)
        return 1
    if not USERNAME:
        print("Provide INVESTOR_USERNAME", file=sys.stderr)
        return 1

    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASSWORD, timeout=20, allow_agent=False, look_for_keys=False)

    _, identity_out = run(
        client,
        f"""docker exec sfms-postgres psql -U sfms -d sfms_identity -P pager=off -t -A -c "SELECT \\"Id\\" FROM \\"AbpUsers\\" WHERE \\"UserName\\" = '{USERNAME.replace("'", "''")}';" """,
    )
    user_id = identity_out.split("\n")[0].strip() if identity_out else ""
    if not user_id or user_id.startswith("[exit"):
        print(f"User not found: {USERNAME}", file=sys.stderr)
        client.close()
        return 1

    _, profile_out = run(
        client,
        f"""docker exec sfms-postgres psql -U sfms -d sfms_investor_profile -P pager=off -t -A -c "SELECT \\"IdentityNumber\\" FROM \\"AppInvestors\\" WHERE \\"UserId\\" = '{user_id}';" """,
    )
    identity_number = profile_out.split("\n")[0].strip() if profile_out else ""
    if not identity_number:
        print("Investor profile not found", file=sys.stderr)
        client.close()
        return 1

    credential_id = str(uuid.uuid4())
    concurrency = uuid.uuid4().hex[:40]
    insert_sql = f"""
INSERT INTO "InvestorFaceCredentials" (
  "Id", "UserId", "FaceTemplate", "SourceRegistrationSessionId",
  "EnrolledAt", "IsActive", "ExtraProperties", "ConcurrencyStamp",
  "CreationTime", "IsDeleted"
)
SELECT
  '{credential_id}',
  '{user_id}',
  rs."DocumentFaceTemplate",
  rs."Id",
  NOW(),
  TRUE,
  '{{}}',
  '{concurrency}',
  NOW(),
  FALSE
FROM "RegistrationSessions" rs
WHERE rs."IdentityNumber" = '{identity_number.replace("'", "''")}'
  AND rs."Status" = 4
  AND rs."DocumentFaceTemplate" IS NOT NULL
  AND NOT EXISTS (
    SELECT 1 FROM "InvestorFaceCredentials" c
    WHERE c."UserId" = '{user_id}' AND c."IsActive" = TRUE AND c."IsDeleted" = FALSE
  )
ORDER BY rs."CompletedAt" DESC NULLS LAST, rs."CreationTime" DESC
LIMIT 1;
"""

    with tempfile.NamedTemporaryFile("w", suffix=".sql", delete=False, encoding="utf-8") as tmp:
        tmp.write(insert_sql)
        local_path = tmp.name

    remote_path = "/tmp/sfms-backfill-face-credential.sql"
    sftp = client.open_sftp()
    try:
        sftp.put(local_path, remote_path)
    finally:
        sftp.close()
        os.unlink(local_path)

    run(
        client,
        f"docker cp {remote_path} sfms-postgres:/tmp/backfill-face-credential.sql && docker exec sfms-postgres psql -U sfms -d sfms_ekyc -P pager=off -f /tmp/backfill-face-credential.sql",
    )
    run(
        client,
        f"""docker exec sfms-postgres psql -U sfms -d sfms_ekyc -P pager=off -c "SELECT \\"Id\\", \\"UserId\\", octet_length(\\"FaceTemplate\\") AS template_bytes, \\"EnrolledAt\\" FROM \\"InvestorFaceCredentials\\" WHERE \\"UserId\\" = '{user_id}';" """,
    )

    client.close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
