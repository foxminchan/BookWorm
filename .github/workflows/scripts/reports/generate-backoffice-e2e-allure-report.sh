#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/allure.sh
source "${SCRIPT_DIR}/../lib/allure.sh"

if compgen -G "allure-results/*" >/dev/null; then
  fetch_allure_history "backoffice/history.jsonl" ".allure/history.jsonl"
  bun run allure:generate
  preserve_allure_history ".allure/history.jsonl" "allure-report"
else
  echo "No Backoffice E2E Allure results found to generate report."
fi
