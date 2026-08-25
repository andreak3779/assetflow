#!/usr/bin/env bash
# Bring up the Cosmos DB Emulator and wait for the readiness probe.
# Reference: https://learn.microsoft.com/en-us/azure/cosmos-db/emulator-linux
#
# Usage:
#   ./scripts/cosmos-up.sh                # start (or restart if already running)
#   ./scripts/cosmos-up.sh --recreate    # destroy the data volume first
#
# Environment variables (override defaults):
#   COSMOS_READY_TIMEOUT_SECONDS   max wait for /ready (default 300)
#   COSMOS_READY_URL               health URL (default http://localhost:8080/ready)

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
cd "$REPO_ROOT"

RECREATE=0
for arg in "$@"; do
  case "$arg" in
    --recreate) RECREATE=1 ;;
    -h|--help)
      sed -n '2,15p' "$0"
      exit 0
      ;;
    *)
      echo "Unknown argument: $arg" >&2
      exit 2
      ;;
  esac
done

READY_TIMEOUT="${COSMOS_READY_TIMEOUT_SECONDS:-300}"
READY_URL="${COSMOS_READY_URL:-http://localhost:8080/ready}"

if [[ ! -x "$(command -v docker)" ]] && [[ ! -x "$(command -v podman)" ]]; then
  echo "Error: neither docker nor podman is installed or on PATH." >&2
  exit 1
fi

# Pick a Compose implementation. Prefer `docker compose` (Docker Desktop or Podman Desktop
# shim). Fall back to `podman compose` (Podman 4.7+ bundled Compose, or podman-compose).
COMPOSE=""
if docker compose version >/dev/null 2>&1; then
  COMPOSE="docker compose"
elif podman compose version >/dev/null 2>&1; then
  COMPOSE="podman compose"
else
  echo "Error: neither 'docker compose' nor 'podman compose' is available." >&2
  echo "       Docker Desktop, or Podman Desktop with the Compose engine enabled (Settings -> Resources -> Compose -> Setup)." >&2
  exit 1
fi

if [[ "$RECREATE" -eq 1 ]]; then
  echo "==> Recreating: stopping and removing the data volume."
  $COMPOSE down -v --remove-orphans
fi

echo "==> Starting Cosmos DB Emulator (image: mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator:vnext-latest) via '$COMPOSE'."
$COMPOSE up -d cosmos

echo "==> Waiting for readiness at $READY_URL (timeout ${READY_TIMEOUT}s)."
START=$(date +%s)
ATTEMPT=0
while true; do
  ATTEMPT=$((ATTEMPT + 1))
  # --insecure because the readiness endpoint is served over HTTPS with a self-signed cert.
  # We treat any HTTP 200 as ready; everything else (connection refused, 5xx, TLS error pre-boot)
  # is retried.
  CODE="$(curl -sk -o /dev/null -w '%{http_code}' "$READY_URL" || true)"
  if [[ "$CODE" == "200" ]]; then
    ELAPSED=$(( $(date +%s) - START ))
    echo "==> Ready after ${ELAPSED}s (attempt $ATTEMPT)."
    echo "    SQL API gateway : https://localhost:8081/"
    echo "    Data Explorer   : http://localhost:1234/"
    echo "    Health probe    : $READY_URL"
    echo "    Well-known key  : C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw=="
    exit 0
  fi

  ELAPSED=$(( $(date +%s) - START ))
  if [[ "$ELAPSED" -ge "$READY_TIMEOUT" ]]; then
    echo "Error: emulator did not become ready within ${READY_TIMEOUT}s." >&2
    echo "      Last response code: ${CODE:-<no response>}" >&2
    echo "      Inspect logs with: docker logs assetflow-cosmos (or: podman logs assetflow-cosmos)" >&2
    exit 1
  fi

  sleep 2
done
