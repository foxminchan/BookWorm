#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib/allure-helpers.sh
source "${SCRIPT_DIR}/lib/allure-helpers.sh"

apps=(backoffice storefront commerce)

for app in "${apps[@]}"; do
  if [[ -d "apps/${app}" ]]; then
    fetch_allure_history "$app" "apps/${app}/.allure/history.jsonl"
  fi
done

./node_modules/.bin/turbo run allure:generate --affected --continue

for app in "${apps[@]}"; do
  publish_allure_history "apps/${app}/.allure/history.jsonl" "apps/${app}/allure-report"
done
