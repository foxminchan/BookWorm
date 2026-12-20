#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/allure.sh
source "${SCRIPT_DIR}/../lib/allure.sh"

for app in "${FRONTEND_APPS[@]}"; do
  if [[ -d "apps/${app}" ]]; then
    fetch_allure_history "${app}/history.jsonl" "apps/${app}/.allure/history.jsonl"
  fi
done

./node_modules/.bin/turbo run allure:generate --affected --continue --only

for app in "${FRONTEND_APPS[@]}"; do
  preserve_allure_history "apps/${app}/.allure/history.jsonl" "apps/${app}/allure-report"
done
