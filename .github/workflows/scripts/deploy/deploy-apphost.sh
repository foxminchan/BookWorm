#!/usr/bin/env bash
set -euo pipefail

: "${ASPIRE_ENVIRONMENT:?ASPIRE_ENVIRONMENT is required}"
: "${PIPELINE_LOG_LEVEL:?PIPELINE_LOG_LEVEL is required}"

deploy_args=(
  --environment "$ASPIRE_ENVIRONMENT"
  --pipeline-log-level "$PIPELINE_LOG_LEVEL"
  --include-exception-details
  --non-interactive
  --nologo
)

if [[ "${CLEAR_CACHE:-false}" == "true" ]]; then
  deploy_args+=(--clear-cache)
fi

aspire deploy "${deploy_args[@]}"
