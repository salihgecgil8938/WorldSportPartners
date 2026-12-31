#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT/apps/web"
npm ci
npm run build
cd "$ROOT/apps/admin"
npm ci
npx vite build --base=/admin/
mkdir -p "$ROOT/apps/web/dist/admin"
cp -R dist/. "$ROOT/apps/web/dist/admin/"
if [[ -f public/runtime-config.json ]]; then
  cp public/runtime-config.json "$ROOT/apps/web/dist/runtime-config.json"
  cp public/runtime-config.json "$ROOT/apps/web/dist/admin/runtime-config.json"
fi
