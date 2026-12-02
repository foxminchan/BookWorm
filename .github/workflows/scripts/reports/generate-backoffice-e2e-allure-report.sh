#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/allure.sh
source "${SCRIPT_DIR}/../lib/allure.sh"

if compgen -G "apps/backoffice/allure-results/*" >/dev/null; then
  fetch_allure_history "backoffice/history.jsonl" "apps/backoffice/.allure/history.jsonl"
  ./node_modules/.bin/turbo run allure:generate --filter=@bookworm/backoffice --only
  preserve_allure_history "apps/backoffice/.allure/history.jsonl" "apps/backoffice/allure-report"
else
  echo "No Backoffice E2E Allure results found to generate report."
fi
