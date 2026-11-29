#!/usr/bin/env bash
set -euo pipefail

shopt -s nullglob
sf_result_dirs=(../../allure-results-all/fe-sf*/allure-results)
if [[ ${#sf_result_dirs[@]} -gt 0 ]]; then
  mkdir -p apps/storefront/.allure
  curl -sfL --proto '=https' --tlsv1.2 "https://foxminchan.github.io/BookWorm/reports/storefront/history.jsonl" -o apps/storefront/.allure/history.jsonl || rm -f apps/storefront/.allure/history.jsonl
  ./node_modules/.bin/allure generate "${sf_result_dirs[@]}" --clean --config ./apps/storefront/allurerc.mjs --output ../../docs/dist/reports/storefront
  if [[ -f apps/storefront/.allure/history.jsonl ]]; then
    cp apps/storefront/.allure/history.jsonl ../../docs/dist/reports/storefront/history.jsonl
  fi
fi
