#!/usr/bin/env bash
# Shared helpers for BookWorm CI workflow scripts.

# shellcheck disable=SC2034
FRONTEND_APPS=(backoffice storefront commerce)

dir_has_files() {
  local dir="$1"
  [[ -d "$dir" && -n "$(ls -A "$dir" 2>/dev/null)" ]]
}

_PARALLEL_PIDS=()
_PARALLEL_NAMES=()

run_parallel() {
  local name="$1"
  shift
  "$@" &
  _PARALLEL_PIDS+=("$!")
  _PARALLEL_NAMES+=("$name")
}

wait_parallel() {
  local label="${1:-Task}"
  local failed=0
  local i
  for i in "${!_PARALLEL_PIDS[@]}"; do
    if ! wait "${_PARALLEL_PIDS[$i]}"; then
      echo "::error::${label} failed: ${_PARALLEL_NAMES[$i]}"
      failed=1
    fi
  done
  _PARALLEL_PIDS=()
  _PARALLEL_NAMES=()
  return "$failed"
}
