#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/allure.sh
source "${SCRIPT_DIR}/../lib/allure.sh"

shopt -s nullglob
sf_result_dirs=(../../allure-results-all/fe-sf*/allure-results)

generate_allure_report \
  "storefront/history.jsonl" \
  "apps/storefront/.allure/history.jsonl" \
  "./apps/storefront/allurerc.mjs" \
  "../../docs/dist/reports/storefront" \
  "No Storefront Allure results found to generate combined report." \
  "${sf_result_dirs[@]}"
