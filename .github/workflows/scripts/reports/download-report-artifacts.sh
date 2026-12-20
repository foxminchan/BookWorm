#!/usr/bin/env bash
set -euo pipefail

mode="${1:?Usage: $0 <results|reports>}"

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/common.sh
source "${SCRIPT_DIR}/../lib/common.sh"

case "$mode" in
  results | reports) ;;
  *)
    echo "::error::Invalid mode '$mode'. Expected 'results' or 'reports'."
    exit 1
    ;;
esac

resolve_latest_run_id() {
  local workflow="$1"
  gh run list \
    --workflow "$workflow" \
    --branch main \
    --event push \
    --status success \
    --limit 1 \
    --json databaseId \
    --jq '.[0].databaseId // empty'
}

readonly SONAR_WORKFLOW="sonar.yml"
readonly FRONTEND_WORKFLOW="frontend-ci.yml"

sonar_run_id=""
frontend_run_id=""

download_artifact() {
  local workflow="$1"
  local name="$2"
  local dest="$3"
  local run_id=""

  case "$workflow" in
    "$SONAR_WORKFLOW") run_id="$sonar_run_id" ;;
    "$FRONTEND_WORKFLOW") run_id="$frontend_run_id" ;;
    *)
      echo "::error::Unknown workflow '${workflow}' for artifact '${name}'."
      return 1
      ;;
  esac

  if [[ -z "$run_id" ]]; then
    echo "::warning::No successful push run found on main for ${workflow}; skipping ${name}."
    return 0
  fi

  mkdir -p "$dest"
  if ! gh run download "$run_id" --name "$name" --dir "$dest"; then
    echo "::warning::Artifact '${name}' not found in ${workflow} run ${run_id}."
  fi
}

queue_download() {
  local workflow="$1"
  local name="$2"
  local dest="$3"
  run_parallel "$name" download_artifact "$workflow" "$name" "$dest"
}

# Resolve both workflow run IDs in parallel first.
sonar_tmp="$(mktemp)"
frontend_tmp="$(mktemp)"
trap 'rm -f "$sonar_tmp" "$frontend_tmp"' EXIT

resolve_latest_run_id "$SONAR_WORKFLOW" >"$sonar_tmp" &
pid_sonar=$!
resolve_latest_run_id "$FRONTEND_WORKFLOW" >"$frontend_tmp" &
pid_frontend=$!

wait "$pid_sonar" || true
wait "$pid_frontend" || true

sonar_run_id="$(tr -d '[:space:]' <"$sonar_tmp")"
frontend_run_id="$(tr -d '[:space:]' <"$frontend_tmp")"

if [[ "$mode" == "results" ]]; then
  queue_download "$SONAR_WORKFLOW"    "allure-results-be-unit"     "allure-results-all/be-unit/allure-results"
  queue_download "$SONAR_WORKFLOW"    "allure-results-be-contract" "allure-results-all/be-contract/allure-results"
  queue_download "$FRONTEND_WORKFLOW" "allure-results-fe-bo"       "allure-results-all/fe-bo/allure-results"
  queue_download "$FRONTEND_WORKFLOW" "allure-results-fe-bo-e2e"   "allure-results-all/fe-bo-e2e/allure-results"
  queue_download "$FRONTEND_WORKFLOW" "allure-results-fe-sf"       "allure-results-all/fe-sf/allure-results"
  queue_download "$FRONTEND_WORKFLOW" "allure-results-fe-sf-e2e"   "allure-results-all/fe-sf-e2e/allure-results"
  queue_download "$FRONTEND_WORKFLOW" "allure-results-fe-cm"       "allure-results-all/fe-cm/allure-results"
  queue_download "$FRONTEND_WORKFLOW" "allure-results-fe-cm-e2e"   "allure-results-all/fe-cm-e2e/allure-results"
  queue_download "$SONAR_WORKFLOW"    "coverage-report-backend"    "coverage-backend"
  queue_download "$FRONTEND_WORKFLOW" "coverage-report-frontend"   "coverage-frontend"
else
  queue_download "$SONAR_WORKFLOW"    "allure-report-backend"      "docs/dist/reports/backend"
  queue_download "$FRONTEND_WORKFLOW" "allure-report-backoffice"   "docs/dist/reports/backoffice"
  queue_download "$FRONTEND_WORKFLOW" "allure-report-storefront"   "docs/dist/reports/storefront"
  queue_download "$FRONTEND_WORKFLOW" "allure-report-commerce"     "docs/dist/reports/commerce"
  queue_download "$SONAR_WORKFLOW"    "tunit-report-backend"       "docs/dist/reports/tunit"
fi

wait_parallel "Download task"
