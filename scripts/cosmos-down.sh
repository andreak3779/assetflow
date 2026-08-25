#!/usr/bin/env bash
# Stop the Cosmos DB Emulator.
#
# Usage:
#   ./scripts/cosmos-down.sh             # stop + remove container, keep data volume
#   ./scripts/cosmos-down.sh --purge    # also remove the data volume

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
cd "$REPO_ROOT"

PURGE=0
for arg in "$@"; do
  case "$arg" in
    --purge) PURGE=1 ;;
    -h|--help)
      sed -n '2,10p' "$0"
      exit 0
      ;;
    *)
      echo "Unknown argument: $arg" >&2
      exit 2
      ;;
  esac
done

if [[ "$PURGE" -eq 1 ]]; then
  echo "==> Stopping and removing container AND data volume."
else
  echo "==> Stopping and removing container (data volume retained)."
fi

# Engine-agnostic: prefer `docker compose`, fall back to `podman compose`.
COMPOSE=""
if docker compose version >/dev/null 2>&1; then
  COMPOSE="docker compose"
elif podman compose version >/dev/null 2>&1; then
  COMPOSE="podman compose"
else
  echo "Error: neither 'docker compose' nor 'podman compose' is available." >&2
  exit 1
fi

if [[ "$PURGE" -eq 1 ]]; then
  $COMPOSE down -v --remove-orphans
else
  $COMPOSE down --remove-orphans
fi
