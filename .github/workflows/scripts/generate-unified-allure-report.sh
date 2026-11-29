#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib/allure-helpers.sh
source "${SCRIPT_DIR}/lib/allure-helpers.sh"

shopt -s nullglob
collect_nonempty_dirs ../../allure-results-all/*/allure-results
if [[ ${#NONEMPTY_DIRS[@]} -gt 0 ]]; then
  history_file=".allure/history.jsonl"
  output_dir="../../docs/dist/reports"
  fetch_allure_history "" "$history_file"
  ./node_modules/.bin/allure generate "${NONEMPTY_DIRS[@]}" --clean --config ./allurerc.mjs --output "$output_dir"
  publish_allure_history "$history_file" "$output_dir"
else
  echo "No Allure results found to merge."
fi
