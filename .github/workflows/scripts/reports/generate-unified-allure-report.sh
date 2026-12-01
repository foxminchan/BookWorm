#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/allure.sh
source "${SCRIPT_DIR}/../lib/allure.sh"

shopt -s nullglob
result_dirs=(../../allure-results-all/*/allure-results)

generate_allure_report \
  "history.jsonl" \
  ".allure/history.jsonl" \
  "./allurerc.mjs" \
  "../../docs/dist/reports" \
  "No Allure results found to merge." \
  "${result_dirs[@]}"
