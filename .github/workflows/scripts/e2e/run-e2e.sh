#!/usr/bin/env bash
set -euo pipefail

app="${1:?Usage: $0 <backoffice|storefront|commerce>}"

pids=()
logs=()

cleanup() {
  for pid in "${pids[@]}"; do
    kill "$pid" 2>/dev/null || true
    wait "$pid" 2>/dev/null || true
  done
  for log in "${logs[@]}"; do
    rm -f "$log"
  done
}
trap cleanup EXIT

wait_for_url() {
  local max_wait="$1"
  shift
  local ready=false
  for ((i = 1; i <= max_wait; i++)); do
    local all_ok=true
    for check_url in "$@"; do
      if ! curl -sf --max-time 2 "$check_url" >/dev/null; then
        all_ok=false
        break
      fi
    done
    if [[ "$all_ok" == "true" ]]; then
      echo "Server(s) ready after ${i}s"
      ready=true
      break
    fi
    for idx in "${!pids[@]}"; do
      if ! kill -0 "${pids[$idx]}" 2>/dev/null; then
        echo "::error::Dev process exited unexpectedly:"
        cat "${logs[$idx]}"
        exit 1
      fi
    done
    sleep 1
  done

  if [[ "$ready" != "true" ]]; then
    echo "::error::Timed out waiting for dev server(s) after ${max_wait}s:"
    for log in "${logs[@]}"; do
      echo "--- $log ---"
      cat "$log"
    done
    exit 1
  fi
}

case "$app" in
  backoffice)
    port="${BACKOFFICE_PORT:-3001}"
    url="${BACKOFFICE_URL:-http://localhost:${port}/backoffice}"
    max_wait="${BACKOFFICE_WAIT_SECONDS:-60}"
    bo_log="$(mktemp "${RUNNER_TEMP:-/tmp}/backoffice-dev.XXXXXX.log")"
    logs+=("$bo_log")

    ./node_modules/.bin/turbo run dev --filter=@bookworm/backoffice -- --port "$port" > "$bo_log" 2>&1 &
    pids+=($!)

    echo "Waiting for Backoffice standalone dev server on ${url}..."
    wait_for_url "$max_wait" "$url"

    ./node_modules/.bin/turbo run test:e2e:ci --filter=@bookworm/backoffice
    ;;

  storefront|commerce)
    storefront_port="${STOREFRONT_PORT:-3000}"
    commerce_port="${COMMERCE_PORT:-3001}"
    if [[ "$app" == "storefront" ]]; then
      proxy_port="${STOREFRONT_PROXY_PORT:-3024}"
      url="${STOREFRONT_URL:-http://localhost:${proxy_port}}"
      max_wait="${STOREFRONT_WAIT_SECONDS:-60}"
      routes=(/shop /shop/18f918e7-8b9a-4e8c-a1d2-0e3f4a5b6c7d /about /shipping /returns /categories /publishers /account /account/orders /checkout /checkout/confirmation)
    else
      proxy_port="${COMMERCE_PROXY_PORT:-3024}"
      url="${COMMERCE_URL:-http://localhost:${proxy_port}}"
      max_wait="${COMMERCE_WAIT_SECONDS:-60}"
      routes=(/basket /account /account/orders /checkout/confirmation)
    fi

    sf_log="$(mktemp "${RUNNER_TEMP:-/tmp}/storefront-dev.XXXXXX.log")"
    cm_log="$(mktemp "${RUNNER_TEMP:-/tmp}/commerce-dev.XXXXXX.log")"
    px_log="$(mktemp "${RUNNER_TEMP:-/tmp}/microfrontends-proxy.XXXXXX.log")"
    logs+=("$sf_log" "$cm_log" "$px_log")

    ./node_modules/.bin/turbo run generate --filter=@workspace/api-client

    bun run --cwd apps/storefront dev -- --port "$storefront_port" > "$sf_log" 2>&1 &
    pids+=($!)

    bun run --cwd apps/commerce dev -- --port "$commerce_port" > "$cm_log" 2>&1 &
    pids+=($!)

    bun run --cwd apps/storefront microfrontends proxy microfrontends.json --local-apps storefront commerce --port "$proxy_port" > "$px_log" 2>&1 &
    pids+=($!)

    echo "Waiting for Storefront & Commerce dev servers via microfrontends proxy on ${url}..."
    wait_for_url "$max_wait" "${url}/" "${url}/basket"

    echo "Warming up ${app} routes..."
    for route in "${routes[@]}"; do
      curl -sf --max-time 15 "${url}${route}" >/dev/null || true
    done

    BASE_URL="$url" ./node_modules/.bin/turbo run test:e2e:ci --filter="@bookworm/${app}"
    ;;

  *)
    echo "::error::Unsupported E2E app: ${app}" >&2
    exit 1
    ;;
esac
