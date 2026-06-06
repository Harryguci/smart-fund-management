#!/usr/bin/env python3
"""Check eKYC face data for a registered investor on IM VPS Postgres."""

from __future__ import annotations

import os
import sys

import paramiko

HOST = os.environ.get("IM_VPS_HOST", "157.245.48.34")
USER = os.environ.get("VPS_USER", "root")
PASSWORD = os.environ.get("VPS_PASSWORD", "")
USERNAME = os.environ.get("INVESTOR_USERNAME", "chuhuy1")


def run(client: paramiko.SSHClient, cmd: str, timeout: int = 60) -> str:
    print(f"\n$ {cmd[:200]}{'...' if len(cmd) > 200 else ''}")
    _, stdout, stderr = client.exec_command(cmd, timeout=timeout)
    out = stdout.read().decode("utf-8", errors="replace")
    err = stderr.read().decode("utf-8", errors="replace")
    code = stdout.channel.recv_exit_status()
    text = (out + err).strip()
    if text:
        print(text)
    print(f"[exit {code}]")
    return text


def psql(client: paramiko.SSHClient, db: str, sql: str) -> str:
    escaped = sql.replace("\\", "\\\\").replace('"', '\\"')
    cmd = f'docker exec sfms-postgres psql -U sfms -d {db} -P pager=off -c "{escaped}"'
    return run(client, cmd)


def main() -> int:
    if not PASSWORD:
        print("Set VPS_PASSWORD", file=sys.stderr)
        return 1

    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASSWORD, timeout=20, allow_agent=False, look_for_keys=False)

    print(f"=== Investor account: {USERNAME} ===")
    psql(
        client,
        "sfms_identity",
        f"SELECT \"Id\", \"UserName\", \"Email\", \"CreationTime\" FROM \"AbpUsers\" WHERE \"UserName\" = '{USERNAME}';",
    )

    psql(
        client,
        "sfms_investor_profile",
        f"""
SELECT i.\"Id\", i.\"UserId\", i.\"FullName\", i.\"IdentityNumber\", i.\"Email\", i.\"Status\", i.\"CreationTime\"
FROM \"AppInvestors\" i
JOIN sfms_identity.public.\"AbpUsers\" u ON u.\"Id\" = i.\"UserId\"
WHERE u.\"UserName\" = '{USERNAME}';
""".replace("\n", " "),
    )

    # Cross-db join may fail; run separate queries
    identity_out = run(
        client,
        f"""docker exec sfms-postgres psql -U sfms -d sfms_identity -P pager=off -t -A -c "SELECT \\"Id\\" FROM \\"AbpUsers\\" WHERE \\"UserName\\" = '{USERNAME}';" """,
    )
    user_id = identity_out.split("\n")[0].strip() if identity_out else ""
    if not user_id or user_id.startswith("[exit"):
        print("Could not resolve user id", file=sys.stderr)
        client.close()
        return 1

    print(f"\n=== Investor profile (UserId={user_id}) ===")
    psql(
        client,
        "sfms_investor_profile",
        f"SELECT \"Id\", \"FullName\", \"IdentityNumber\", \"Email\", \"Status\", \"CreationTime\" FROM \"AppInvestors\" WHERE \"UserId\" = '{user_id}';",
    )

    profile_out = run(
        client,
        f"""docker exec sfms-postgres psql -U sfms -d sfms_investor_profile -P pager=off -t -A -c "SELECT \\"Id\\", \\"IdentityNumber\\" FROM \\"AppInvestors\\" WHERE \\"UserId\\" = '{user_id}';" """,
    )
    lines = [ln.strip() for ln in profile_out.splitlines() if ln.strip() and not ln.startswith("[exit")]
    investor_id = ""
    identity_number = ""
    if lines:
        parts = lines[0].split("|")
        if len(parts) >= 2:
            investor_id, identity_number = parts[0], parts[1]

    if investor_id:
        print(f"\n=== Identity documents (InvestorId={investor_id}) ===")
        psql(
            client,
            "sfms_investor_profile",
            f"SELECT \"Id\", \"FileName\", \"ContentType\", \"StorageKey\", \"FileSizeBytes\", \"CreationTime\" FROM \"AppInvestorIdentityDocuments\" WHERE \"InvestorId\" = '{investor_id}';",
        )
        psql(
            client,
            "sfms_investor_profile",
            f"SELECT COUNT(*) AS blob_rows FROM \"AbpBlobContainers\" WHERE \"ContainerName\" LIKE '%identity%' OR \"Name\" LIKE '%{investor_id}%';",
        )

    print(f"\n=== eKYC registration session (IdentityNumber={identity_number or 'unknown'}) ===")
    if identity_number:
        psql(
            client,
            "sfms_ekyc",
            f"""
SELECT \"Id\", \"Status\", \"FullName\", \"IdentityNumber\",
       \"DocumentFaceDetected\", \"FaceVerified\",
       \"BestSimilarityScore\",
       octet_length(\"DocumentFaceTemplate\") AS face_template_bytes,
       octet_length(\"DocumentImage\") AS document_image_bytes,
       \"DocumentFileName\", \"CompletedAt\", \"CreationTime\"
FROM \"RegistrationSessions\"
WHERE \"IdentityNumber\" = '{identity_number}'
ORDER BY \"CreationTime\" DESC
LIMIT 3;
""".replace("\n", " "),
        )

        session_out = run(
            client,
            f"""docker exec sfms-postgres psql -U sfms -d sfms_ekyc -P pager=off -t -A -c "SELECT \\"Id\\" FROM \\"RegistrationSessions\\" WHERE \\"IdentityNumber\\" = '{identity_number}' ORDER BY \\"CreationTime\\" DESC LIMIT 1;" """,
        )
        session_lines = [ln.strip() for ln in session_out.splitlines() if ln.strip() and not ln.startswith("[exit")]
        session_id = session_lines[0] if session_lines else ""
        if session_id:
            print(f"\n=== Verification attempts (SessionId={session_id}) ===")
            psql(
                client,
                "sfms_ekyc",
                f"""
SELECT \"Direction\", \"Succeeded\", \"SimilarityScore\",
       octet_length(\"ImageBytes\") AS image_bytes,
       \"CreationTime\"
FROM \"RegistrationVerificationAttempts\"
WHERE \"SessionId\" = '{session_id}'
ORDER BY \"CreationTime\";
""".replace("\n", " "),
            )

    print("\n=== Recent completed eKYC sessions (last 5) ===")
    psql(
        client,
        "sfms_ekyc",
        """
SELECT \"Id\", \"Status\", \"IdentityNumber\", \"DocumentFaceDetected\", \"FaceVerified\",
       \"BestSimilarityScore\",
       octet_length(\"DocumentFaceTemplate\") AS face_template_bytes,
       \"CompletedAt\"
FROM \"RegistrationSessions\"
WHERE \"Status\" = 4
ORDER BY \"CompletedAt\" DESC NULLS LAST
LIMIT 5;
""".replace("\n", " "),
    )

    if user_id:
        print(f"\n=== Face login credential (UserId={user_id}) ===")
        psql(
            client,
            "sfms_ekyc",
            f"SELECT \"Id\", \"UserId\", \"IsActive\", octet_length(\"FaceTemplate\") AS template_bytes, \"EnrolledAt\", \"LastUsedAt\", \"SourceRegistrationSessionId\" FROM \"InvestorFaceCredentials\" WHERE \"UserId\" = '{user_id}';",
        )

    client.close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
