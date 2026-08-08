#!/usr/bin/env sh
set -eu

ROOT=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
cd "$ROOT"

dotnet test Ebanking.slnx

for app in src/apps/web-customer src/apps/web-admin; do
  if [ -f "$app/package.json" ]; then
    (
      cd "$app"
      if [ -f package-lock.json ]; then npm ci; else npm install; fi
      npm run build
    )
  fi
done

if command -v docker >/dev/null 2>&1; then
  docker compose -f deploy/compose/docker-compose.yml config --quiet
else
  echo "Docker is unavailable; skipping Compose validation." >&2
fi
