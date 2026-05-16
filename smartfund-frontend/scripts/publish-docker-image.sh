#!/usr/bin/env bash
# Build frontend image locally (.env.prod -> NEXT_PUBLIC_* at build time) and push to registry.
# Usage: ./scripts/publish-docker-image.sh [image] [--no-push]

set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
IMAGE="${1:-chuhuy/sfms:frontend}"
NO_PUSH="${2:-}"

if [[ ! -f "$ROOT/.env.prod" ]]; then
  echo "Missing $ROOT/.env.prod — copy .env.prod.example to .env.prod and edit it first." >&2
  exit 1
fi

cd "$ROOT"
echo "Building $IMAGE (NEXT_PUBLIC_* from .env.prod)..."
docker build -t "$IMAGE" -f Dockerfile .

if [[ "$NO_PUSH" != "--no-push" ]]; then
  echo "Pushing $IMAGE..."
  docker push "$IMAGE"
fi

echo "Done. On VPS: docker compose -f docker-compose.frontend.yml pull && docker compose -f docker-compose.frontend.yml up -d"
