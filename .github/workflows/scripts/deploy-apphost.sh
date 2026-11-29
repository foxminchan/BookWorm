#!/usr/bin/env bash
set -euo pipefail

args=(
  deploy
  --environment "$ASPIRE_ENVIRONMENT"
  --pipeline-log-level "$PIPELINE_LOG_LEVEL"
  --non-interactive
  --nologo
)

if [[ "${PIPELINE_LOG_LEVEL:-}" == "debug" || "${PIPELINE_LOG_LEVEL:-}" == "trace" || "${RUNNER_DEBUG:-}" == "1" ]]; then
  args+=(--include-exception-details)
fi

if [[ "${CLEAR_CACHE:-}" == "true" ]]; then
  args+=(--clear-cache)
fi

aspire "${args[@]}"
