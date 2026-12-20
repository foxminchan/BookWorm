#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="${GITHUB_WORKSPACE:-$(cd -- "${SCRIPT_DIR}/../../../.." && pwd)}"

pids=()
names=()

run_in_dir() {
  local name="$1"
  local dir="$2"
  local script="$3"
  shift 3
  (
    cd "$dir"
    bash "${SCRIPT_DIR}/${script}" "$@"
  ) &
  pids+=("$!")
  names+=("$name")
}

run_in_dir "backoffice-allure" "${REPO_ROOT}/src/Clients" "generate-combined-allure-report.sh" backoffice fe-bo
run_in_dir "storefront-allure" "${REPO_ROOT}/src/Clients" "generate-combined-allure-report.sh" storefront fe-sf
run_in_dir "commerce-allure"   "${REPO_ROOT}/src/Clients" "generate-combined-allure-report.sh" commerce fe-cm
run_in_dir "coverage-reports"  "${REPO_ROOT}"             "publish-coverage-reports.sh"
run_in_dir "tunit-manifest"    "${REPO_ROOT}"             "generate-tunit-manifest.sh"

failed=0
for i in "${!pids[@]}"; do
  if ! wait "${pids[$i]}"; then
    echo "::error::Report task failed: ${names[$i]}"
    failed=1
  fi
done
exit "$failed"
