#!/usr/bin/env bash
set -euo pipefail

bun run dev -- --port 3001 > /tmp/backoffice-dev.log 2>&1 &
DEV_PID=$!
cleanup() {
  kill "$DEV_PID" 2>/dev/null || true
}
trap cleanup EXIT

echo "Waiting for Backoffice standalone dev server on http://localhost:3001/backoffice..."
for i in $(seq 1 60); do
  if curl -sf http://localhost:3001/backoffice >/dev/null; then
    echo "Backoffice server ready after ${i}s"
    break
  fi
  if ! kill -0 "$DEV_PID" 2>/dev/null; then
    echo "Backoffice dev server exited unexpectedly:"
    cat /tmp/backoffice-dev.log
    exit 1
  fi
  sleep 1
done

if ! curl -sf http://localhost:3001/backoffice >/dev/null; then
  echo "Timed out waiting for Backoffice dev server:"
  cat /tmp/backoffice-dev.log
  exit 1
fi

bun run test:e2e:ci
