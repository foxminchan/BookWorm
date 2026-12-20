#!/usr/bin/env bash
set -euo pipefail

mode="${1:?Usage: $0 <results|reports>}"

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

sonar_run_id=""
frontend_run_id=""

download_artifact() {
  local workflow="$1"
  local name="$2"
  local dest="$3"
  local run_id=""

  case "$workflow" in
    sonar.yml) run_id="$sonar_run_id" ;;
    frontend-ci.yml) run_id="$frontend_run_id" ;;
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

pids=()
names=()

queue_download() {
  local workflow="$1"
  local name="$2"
  local dest="$3"
  download_artifact "$workflow" "$name" "$dest" &
  pids+=("$!")
  names+=("$name")
}

# Resolve both workflow run IDs in parallel first.
sonar_tmp="$(mktemp)"
frontend_tmp="$(mktemp)"
trap 'rm -f "$sonar_tmp" "$frontend_tmp"' EXIT

resolve_latest_run_id "sonar.yml" >"$sonar_tmp" &
pid_sonar=$!
resolve_latest_run_id "frontend-ci.yml" >"$frontend_tmp" &
pid_frontend=$!

wait "$pid_sonar" || true
wait "$pid_frontend" || true

sonar_run_id="$(tr -d '[:space:]' <"$sonar_tmp")"
frontend_run_id="$(tr -d '[:space:]' <"$frontend_tmp")"

if [[ "$mode" == "results" ]]; then
  queue_download "sonar.yml"       "allure-results-be-unit"     "allure-results-all/be-unit/allure-results"
  queue_download "sonar.yml"       "allure-results-be-contract" "allure-results-all/be-contract/allure-results"
  queue_download "frontend-ci.yml" "allure-results-fe-bo"       "allure-results-all/fe-bo/allure-results"
  queue_download "frontend-ci.yml" "allure-results-fe-bo-e2e"   "allure-results-all/fe-bo-e2e/allure-results"
  queue_download "frontend-ci.yml" "allure-results-fe-sf"       "allure-results-all/fe-sf/allure-results"
  queue_download "frontend-ci.yml" "allure-results-fe-sf-e2e"   "allure-results-all/fe-sf-e2e/allure-results"
  queue_download "frontend-ci.yml" "allure-results-fe-cm"       "allure-results-all/fe-cm/allure-results"
  queue_download "frontend-ci.yml" "allure-results-fe-cm-e2e"   "allure-results-all/fe-cm-e2e/allure-results"
  queue_download "sonar.yml"       "coverage-report-backend"    "coverage-backend"
  queue_download "frontend-ci.yml" "coverage-report-frontend"   "coverage-frontend"
else
  queue_download "sonar.yml"       "allure-report-backend"      "docs/dist/reports/backend"
  queue_download "frontend-ci.yml" "allure-report-backoffice"   "docs/dist/reports/backoffice"
  queue_download "frontend-ci.yml" "allure-report-storefront"   "docs/dist/reports/storefront"
  queue_download "frontend-ci.yml" "allure-report-commerce"     "docs/dist/reports/commerce"
  queue_download "sonar.yml"       "tunit-report-backend"       "docs/dist/reports/tunit"
fi

failed=0
for i in "${!pids[@]}"; do
  if ! wait "${pids[$i]}"; then
    echo "::error::Download task failed: ${names[$i]}"
    failed=1
  fi
done
exit "$failed"
