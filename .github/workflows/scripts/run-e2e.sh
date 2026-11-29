#!/usr/bin/env bash
set -euo pipefail

app="${1:?Usage: $0 <backoffice|storefront>}"

PIDS=()
cleanup() {
  local pid
  for pid in "${PIDS[@]}"; do
    pkill -P "$pid" 2>/dev/null || true
    kill "$pid" 2>/dev/null || true
  done
}
trap cleanup EXIT

wait_for_url() {
  local name="$1"
  local url="$2"
  local pid="$3"
  local log_file="$4"

  echo "Waiting for ${name} on ${url}..."
  for i in $(seq 1 60); do
    if curl -sf "$url" >/dev/null; then
      echo "${name} ready after ${i}s"
      return 0
    fi
    if ! kill -0 "$pid" 2>/dev/null; then
      echo "${name} exited unexpectedly:"
      cat "$log_file"
      return 1
    fi
    sleep 1
  done

  echo "Timed out waiting for ${name}:"
  cat "$log_file"
  return 1
}

case "$app" in
  backoffice)
    bun run dev -- --port 3001 > /tmp/backoffice-dev.log 2>&1 &
    PIDS+=("$!")
    wait_for_url "Backoffice dev server" "http://localhost:3001/backoffice" "${PIDS[0]}" "/tmp/backoffice-dev.log"
    bun run test:e2e:ci
    ;;
  storefront)
    COMMERCE_DIR="${GITHUB_WORKSPACE}/src/Clients/apps/commerce"
    STOREFRONT_DIR="${GITHUB_WORKSPACE}/src/Clients/apps/storefront"

    (
      cd "$COMMERCE_DIR"
      exec bun run dev -- --port 3001
    ) > /tmp/commerce-dev.log 2>&1 &
    COMMERCE_PID=$!
    PIDS+=("$COMMERCE_PID")

    (
      cd "$STOREFRONT_DIR"
      exec bun run dev -- --port 3000
    ) > /tmp/storefront-dev.log 2>&1 &
    STOREFRONT_PID=$!
    PIDS+=("$STOREFRONT_PID")

    wait_for_url "Commerce dev server" "http://localhost:3001/basket" "$COMMERCE_PID" "/tmp/commerce-dev.log"
    wait_for_url "Storefront dev server" "http://localhost:3000" "$STOREFRONT_PID" "/tmp/storefront-dev.log"

    ./node_modules/.bin/microfrontends proxy \
      --local-apps storefront commerce \
      --port 3024 \
      ./microfrontends.json > /tmp/microfrontends-proxy.log 2>&1 &
    PROXY_PID=$!
    PIDS+=("$PROXY_PID")

    wait_for_url "Microfrontends proxy" "http://localhost:3024" "$PROXY_PID" "/tmp/microfrontends-proxy.log"

    BASE_URL="http://localhost:3024" bun run test:e2e:ci
    ;;
  *)
    echo "::error::Unsupported E2E app: ${app} (expected: backoffice or storefront)" >&2
    exit 1
    ;;
esac
