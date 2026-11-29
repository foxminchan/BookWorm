#!/usr/bin/env bash
set -euo pipefail

app="${1:?Usage: $0 <app> <artifact-prefix>}"
prefix="${2:?Usage: $0 <app> <artifact-prefix>}"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib/allure-helpers.sh
source "${SCRIPT_DIR}/lib/allure-helpers.sh"

shopt -s nullglob
collect_nonempty_dirs ../../allure-results-all/"${prefix}"*/allure-results
if [[ ${#NONEMPTY_DIRS[@]} -gt 0 ]]; then
  history_file="apps/${app}/.allure/history.jsonl"
  output_dir="../../docs/dist/reports/${app}"
  fetch_allure_history "$app" "$history_file"
  ./node_modules/.bin/allure generate "${NONEMPTY_DIRS[@]}" --clean --config "./apps/${app}/allurerc.mjs" --output "$output_dir"
  publish_allure_history "$history_file" "$output_dir"
else
  echo "No ${app} Allure results found to combine."
fi
