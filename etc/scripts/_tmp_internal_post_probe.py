import subprocess


def run(label: str, cmd: list[str], input_text: str | None = None) -> None:
    print(f"== {label} ==")
    result = subprocess.run(
        cmd,
        input=input_text,
        text=True,
        capture_output=True,
    )
    print(f"RC={result.returncode}")
    if result.stdout:
        print(result.stdout)
    if result.stderr:
        print(result.stderr)


body = '{"symbols":["FPT"],"force_regenerate":false}'
raw_get = "printf 'GET /health HTTP/1.1\\r\\nHost: sfms-predictive-analytics-service\\r\\nConnection: close\\r\\n\\r\\n' | nc -w 5 172.18.0.7 8002"
raw_post = (
    "printf 'POST /api/v1/analysis/trigger HTTP/1.1\\r\\n"
    "Host: sfms-predictive-analytics-service\\r\\n"
    "Content-Type: application/json\\r\\n"
    f"Content-Length: {len(body)}\\r\\n"
    "Connection: close\\r\\n\\r\\n"
    f"{body}' | nc -w 5 172.18.0.7 8002"
)

run(
    "nginx -> sub-gateway",
    [
        "docker",
        "exec",
        "-i",
        "sfms-local-ai-nginx",
        "curl",
        "-i",
        "-m",
        "20",
        "-X",
        "POST",
        "-H",
        "Content-Type: application/json",
        "--data-raw",
        body,
        "http://sub-gateway:8080/api/predictive/api/v1/analysis/trigger",
    ],
)

run(
    "nginx -> predictive",
    [
        "docker",
        "exec",
        "-i",
        "sfms-local-ai-nginx",
        "curl",
        "-i",
        "-m",
        "20",
        "-X",
        "POST",
        "-H",
        "Content-Type: application/json",
        "--data-raw",
        body,
        "http://sfms-predictive-analytics-service:8002/api/v1/analysis/trigger",
    ],
)

run(
    "nginx -> predictive (no body)",
    [
        "docker",
        "exec",
        "-i",
        "sfms-local-ai-nginx",
        "curl",
        "-i",
        "-m",
        "10",
        "-X",
        "POST",
        "http://sfms-predictive-analytics-service:8002/api/v1/analysis/trigger",
    ],
)

run(
    "raw nc -> predictive health",
    [
        "docker",
        "exec",
        "sfms-local-ai-nginx",
        "sh",
        "-lc",
        raw_get,
    ],
)

run(
    "raw nc -> predictive post",
    [
        "docker",
        "exec",
        "sfms-local-ai-nginx",
        "sh",
        "-lc",
        raw_post,
    ],
)

run(
    "nc -vz nginx -> predictive",
    [
        "docker",
        "exec",
        "sfms-local-ai-nginx",
        "nc",
        "-vz",
        "-w",
        "5",
        "172.18.0.7",
        "8002",
    ],
)

run(
    "nc -vz predictive -> own ip",
    [
        "docker",
        "exec",
        "sfms-predictive-analytics-service",
        "nc",
        "-vz",
        "-w",
        "5",
        "172.18.0.7",
        "8002",
    ],
)
