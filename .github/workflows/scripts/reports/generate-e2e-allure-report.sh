#!/usr/bin/env bash
set -euo pipefail

app="${1:?Usage: $0 <app>}"

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/allure.sh
source "${SCRIPT_DIR}/../lib/allure.sh"

if compgen -G "apps/${app}/allure-results/*" >/dev/null; then
  fetch_allure_history "${app}/history.jsonl" "apps/${app}/.allure/history.jsonl"
  ./node_modules/.bin/turbo run allure:generate --filter="@bookworm/${app}" --only
  preserve_allure_history "apps/${app}/.allure/history.jsonl" "apps/${app}/allure-report"
else
  echo "No ${app} E2E Allure results found to generate report."
fi
