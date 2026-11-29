#!/usr/bin/env bash
set -euo pipefail

if compgen -G "allure-results/*" >/dev/null; then
  mkdir -p .allure
  curl -sfL --proto '=https' --tlsv1.2 "https://foxminchan.github.io/BookWorm/reports/storefront/history.jsonl" -o .allure/history.jsonl || rm -f .allure/history.jsonl
  bun run allure:generate
  if [[ -f .allure/history.jsonl ]]; then
    cp .allure/history.jsonl allure-report/history.jsonl
  fi
fi
