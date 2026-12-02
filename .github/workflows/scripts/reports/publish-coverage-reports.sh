#!/usr/bin/env bash
set -euo pipefail

mkdir -p docs/dist/reports/coverage

if [[ -d coverage-backend && -n "$(ls -A coverage-backend 2>/dev/null)" ]]; then
  mkdir -p docs/dist/reports/coverage/backend
  cp -R coverage-backend/. docs/dist/reports/coverage/backend/
fi

for app in backoffice storefront commerce; do
  src_dir="coverage-frontend/${app}/coverage"
  if [[ -d "$src_dir" && -n "$(ls -A "$src_dir" 2>/dev/null)" ]]; then
    mkdir -p "docs/dist/reports/coverage/${app}" "src/Clients/apps/${app}/coverage"
    cp -R "${src_dir}/." "docs/dist/reports/coverage/${app}/"
    cp -R "${src_dir}/." "src/Clients/apps/${app}/coverage/"
  fi
done
