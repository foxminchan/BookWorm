#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/common.sh
source "${SCRIPT_DIR}/../lib/common.sh"

mkdir -p docs/dist/reports/coverage

if dir_has_files coverage-backend; then
  mkdir -p docs/dist/reports/coverage/backend
  cp -R coverage-backend/. docs/dist/reports/coverage/backend/
fi

for app in "${FRONTEND_APPS[@]}"; do
  src_dir="coverage-frontend/${app}/coverage"
  if dir_has_files "$src_dir"; then
    mkdir -p "docs/dist/reports/coverage/${app}" "src/Clients/apps/${app}/coverage"
    cp -R "${src_dir}/." "docs/dist/reports/coverage/${app}/"
    cp -R "${src_dir}/." "src/Clients/apps/${app}/coverage/"
  fi
done
