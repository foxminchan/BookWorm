#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/allure.sh
source "${SCRIPT_DIR}/../lib/allure.sh"

shopt -s nullglob
bo_result_dirs=(../../allure-results-all/fe-bo*/allure-results)

generate_allure_report \
  "backoffice/history.jsonl" \
  "apps/backoffice/.allure/history.jsonl" \
  "./apps/backoffice/allurerc.mjs" \
  "../../docs/dist/reports/backoffice" \
  "No Backoffice Allure results found to generate combined report." \
  "${bo_result_dirs[@]}"
