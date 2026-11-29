#!/usr/bin/env bash
set -euo pipefail

if [[ "${BACKEND:-}" == "failure" || "${FRONTEND:-}" == "failure" || "${DEPENDENCY_SUBMISSION:-}" == "failure" || "${DEPENDENCY_REVIEW:-}" == "failure" ]]; then
  echo "::error::One or more CI pipelines failed"
  exit 1
fi

echo "All CI pipelines passed or were skipped"
