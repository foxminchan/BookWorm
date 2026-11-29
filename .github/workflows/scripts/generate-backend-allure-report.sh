#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib/allure-helpers.sh
source "${SCRIPT_DIR}/lib/allure-helpers.sh"

shopt -s nullglob
collect_nonempty_dirs ../../allure-results/unit/allure-results ../../allure-results/contract/allure-results
if [[ ${#NONEMPTY_DIRS[@]} -gt 0 ]]; then
  history_file=".allure/history-backend.jsonl"
  output_dir="../../allure-report-backend"
  fetch_allure_history "backend" "$history_file"
  ./node_modules/.bin/allure generate "${NONEMPTY_DIRS[@]}" --clean --config ./allurerc.mjs --output "$output_dir"
  publish_allure_history "$history_file" "$output_dir"
else
  echo "No Backend Allure results found to generate report."
fi
