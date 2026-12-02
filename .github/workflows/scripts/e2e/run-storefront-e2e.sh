#!/usr/bin/env bash
set -euo pipefail

storefront_port="${STOREFRONT_PORT:-3000}"
commerce_port="${COMMERCE_PORT:-3001}"
proxy_port="${STOREFRONT_PROXY_PORT:-3024}"
url="${STOREFRONT_URL:-http://localhost:${proxy_port}}"
max_wait="${STOREFRONT_WAIT_SECONDS:-60}"

sf_log="$(mktemp "${RUNNER_TEMP:-/tmp}/storefront-dev.XXXXXX.log")"
cm_log="$(mktemp "${RUNNER_TEMP:-/tmp}/commerce-dev.XXXXXX.log")"
px_log="$(mktemp "${RUNNER_TEMP:-/tmp}/microfrontends-proxy.XXXXXX.log")"

./node_modules/.bin/turbo run dev --filter=@bookworm/storefront -- --port "$storefront_port" > "$sf_log" 2>&1 &
sf_pid=$!

./node_modules/.bin/turbo run dev --filter=@bookworm/commerce -- --port "$commerce_port" > "$cm_log" 2>&1 &
cm_pid=$!

bun x microfrontends proxy apps/storefront/microfrontends.json --local-apps storefront commerce --port "$proxy_port" > "$px_log" 2>&1 &
px_pid=$!

cleanup() {
  for pid in "$px_pid" "$cm_pid" "$sf_pid"; do
    kill "$pid" 2>/dev/null || true
    wait "$pid" 2>/dev/null || true
  done
  rm -f "$sf_log" "$cm_log" "$px_log"
}
trap cleanup EXIT

echo "Waiting for Storefront & Commerce dev servers via microfrontends proxy on ${url}..."
ready=false
for i in $(seq 1 "$max_wait"); do
  if curl -sf "${url}/" >/dev/null && curl -sf "${url}/basket" >/dev/null; then
    echo "Storefront and Commerce servers ready after ${i}s"
    ready=true
    break
  fi
  if ! kill -0 "$sf_pid" 2>/dev/null; then
    echo "::error::Storefront dev server exited unexpectedly:"
    cat "$sf_log"
    exit 1
  fi
  if ! kill -0 "$cm_pid" 2>/dev/null; then
    echo "::error::Commerce dev server exited unexpectedly:"
    cat "$cm_log"
    exit 1
  fi
  if ! kill -0 "$px_pid" 2>/dev/null; then
    echo "::error::Microfrontends proxy exited unexpectedly:"
    cat "$px_log"
    exit 1
  fi
  sleep 1
done

if [[ "$ready" != "true" ]]; then
  echo "::error::Timed out waiting for Storefront/Commerce dev servers after ${max_wait}s:"
  echo "--- Storefront log ---"
  cat "$sf_log"
  echo "--- Commerce log ---"
  cat "$cm_log"
  echo "--- Microfrontends proxy log ---"
  cat "$px_log"
  exit 1
fi

echo "Warming up Storefront & Commerce routes..."
for route in /shop /about /shipping /returns /categories /publishers /account /account/orders /checkout /checkout/confirmation; do
  curl -sf "${url}${route}" >/dev/null || true
done

BASE_URL="$url" ./node_modules/.bin/turbo run test:e2e:ci --filter=@bookworm/storefront
