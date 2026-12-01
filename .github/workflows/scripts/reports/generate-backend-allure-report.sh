#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/allure.sh
source "${SCRIPT_DIR}/../lib/allure.sh"

shopt -s nullglob
result_dirs=(../../allure-results/unit/allure-results ../../allure-results/contract/allure-results)

generate_allure_report \
  "backend/history.jsonl" \
  ".allure/history-backend.jsonl" \
  "./allurerc.mjs" \
  "../../allure-report-backend" \
  "No Backend Allure results found to generate report." \
  "${result_dirs[@]}"
