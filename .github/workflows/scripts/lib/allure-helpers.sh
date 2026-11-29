#!/usr/bin/env bash

fetch_allure_history() {
  local scope="$1"
  local dest="$2"
  local url="https://foxminchan.github.io/BookWorm/reports${scope:+/${scope}}/history.jsonl"

  mkdir -p "$(dirname "$dest")"
  curl -sfL --proto '=https' --tlsv1.2 --retry 2 --connect-timeout 10 "$url" -o "$dest" || rm -f "$dest"
}

publish_allure_history() {
  local src="$1"
  local output_dir="$2"

  if [[ -f "$src" && -d "$output_dir" ]]; then
    cp "$src" "${output_dir}/history.jsonl"
  fi
}

collect_nonempty_dirs() {
  NONEMPTY_DIRS=()
  local dir
  for dir in "$@"; do
    if [[ -d "$dir" && -n "$(ls -A "$dir" 2>/dev/null)" ]]; then
      NONEMPTY_DIRS+=("$dir")
    fi
  done
}
