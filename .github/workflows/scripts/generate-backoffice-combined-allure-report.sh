#!/usr/bin/env bash
set -euo pipefail

shopt -s nullglob
bo_result_dirs=(../../allure-results-all/fe-bo*/allure-results)
if [[ ${#bo_result_dirs[@]} -gt 0 ]]; then
  mkdir -p apps/backoffice/.allure
  curl -sfL --proto '=https' --tlsv1.2 "https://foxminchan.github.io/BookWorm/reports/backoffice/history.jsonl" -o apps/backoffice/.allure/history.jsonl || rm -f apps/backoffice/.allure/history.jsonl
  ./node_modules/.bin/allure generate "${bo_result_dirs[@]}" --clean --config ./apps/backoffice/allurerc.mjs --output ../../docs/dist/reports/backoffice
  if [[ -f apps/backoffice/.allure/history.jsonl ]]; then
    cp apps/backoffice/.allure/history.jsonl ../../docs/dist/reports/backoffice/history.jsonl
  fi
fi
