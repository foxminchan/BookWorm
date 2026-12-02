#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/allure.sh
source "${SCRIPT_DIR}/../lib/allure.sh"

if compgen -G "apps/storefront/allure-results/*" >/dev/null; then
  fetch_allure_history "storefront/history.jsonl" "apps/storefront/.allure/history.jsonl"
  ./node_modules/.bin/turbo run allure:generate --filter=@bookworm/storefront --only
  preserve_allure_history "apps/storefront/.allure/history.jsonl" "apps/storefront/allure-report"
else
  echo "No Storefront E2E Allure results found to generate report."
fi
