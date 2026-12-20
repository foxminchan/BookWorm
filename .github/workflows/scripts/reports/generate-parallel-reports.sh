#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="${GITHUB_WORKSPACE:-$(cd -- "${SCRIPT_DIR}/../../../.." && pwd)}"
# shellcheck source=../lib/common.sh
source "${SCRIPT_DIR}/../lib/common.sh"

_run_in_dir_cmd() {
  local dir="$1"
  shift
  cd "$dir"
  bash "$@"
}

run_in_dir() {
  local name="$1"
  local dir="$2"
  local script="$3"
  shift 3
  run_parallel "$name" _run_in_dir_cmd "$dir" "${SCRIPT_DIR}/${script}" "$@"
}

run_in_dir "backoffice-allure" "${REPO_ROOT}/src/Clients" "generate-combined-allure-report.sh" backoffice fe-bo
run_in_dir "storefront-allure" "${REPO_ROOT}/src/Clients" "generate-combined-allure-report.sh" storefront fe-sf
run_in_dir "commerce-allure"   "${REPO_ROOT}/src/Clients" "generate-combined-allure-report.sh" commerce fe-cm
run_in_dir "coverage-reports"  "${REPO_ROOT}"             "publish-coverage-reports.sh"
run_in_dir "tunit-manifest"    "${REPO_ROOT}"             "generate-tunit-manifest.sh"

wait_parallel "Report task"
