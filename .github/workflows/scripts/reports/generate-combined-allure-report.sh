#!/usr/bin/env bash
set -euo pipefail

app="${1:?Usage: $0 <app> <artifact_prefix>}"
prefix="${2:?Usage: $0 <app> <artifact_prefix>}"

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/allure.sh
source "${SCRIPT_DIR}/../lib/allure.sh"

shopt -s nullglob
result_dirs=("../../allure-results-all/${prefix}"*/allure-results)

generate_allure_report \
  "${app}/history.jsonl" \
  "apps/${app}/.allure/history.jsonl" \
  "./apps/${app}/allurerc.mjs" \
  "../../docs/dist/reports/${app}" \
  "No ${app} Allure results found to generate combined report." \
  "${result_dirs[@]}"
