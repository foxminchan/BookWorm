#!/usr/bin/env bash
set -euo pipefail

port="${BACKOFFICE_PORT:-3001}"
url="${BACKOFFICE_URL:-http://localhost:${port}/backoffice}"
max_wait="${BACKOFFICE_WAIT_SECONDS:-60}"
log_file="$(mktemp "${RUNNER_TEMP:-/tmp}/backoffice-dev.XXXXXX.log")"

./node_modules/.bin/turbo run dev --filter=@bookworm/backoffice -- --port "$port" > "$log_file" 2>&1 &
dev_pid=$!

cleanup() {
  kill "$dev_pid" 2>/dev/null || true
  wait "$dev_pid" 2>/dev/null || true
  rm -f "$log_file"
}
trap cleanup EXIT

echo "Waiting for Backoffice standalone dev server on ${url}..."
ready=false
for i in $(seq 1 "$max_wait"); do
  if curl -sf "$url" >/dev/null; then
    echo "Backoffice server ready after ${i}s"
    ready=true
    break
  fi
  if ! kill -0 "$dev_pid" 2>/dev/null; then
    echo "::error::Backoffice dev server exited unexpectedly:"
    cat "$log_file"
    exit 1
  fi
  sleep 1
done

if [[ "$ready" != "true" ]]; then
  echo "::error::Timed out waiting for Backoffice dev server after ${max_wait}s:"
  cat "$log_file"
  exit 1
fi

./node_modules/.bin/turbo run test:e2e:ci --filter=@bookworm/backoffice
