#!/usr/bin/env bash
set -euo pipefail

app="${1:?Usage: $0 <app>}"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib/allure-helpers.sh
source "${SCRIPT_DIR}/lib/allure-helpers.sh"

if compgen -G "allure-results/*" >/dev/null; then
  fetch_allure_history "$app" ".allure/history.jsonl"
  bun run allure:generate
  publish_allure_history ".allure/history.jsonl" "allure-report"
else
  echo "No ${app} E2E Allure results found to generate report."
fi
