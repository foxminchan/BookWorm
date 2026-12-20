#!/usr/bin/env bash
# Shared helpers for Allure history fetching and report generation.

_ALLURE_LIB_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=./common.sh
source "${_ALLURE_LIB_DIR}/common.sh"

ALLURE_REPORTS_BASE_URL="${ALLURE_REPORTS_BASE_URL:-https://foxminchan.github.io/BookWorm/reports}"

fetch_allure_history() {
  local history_subpath="$1"
  local dest_file="$2"

  mkdir -p "$(dirname "$dest_file")"
  if ! curl -sfL --proto '=https' --tlsv1.2 --connect-timeout 10 --max-time 30 "${ALLURE_REPORTS_BASE_URL}/${history_subpath}" -o "$dest_file" || [[ ! -s "$dest_file" ]]; then
    rm -f "$dest_file"
  fi
}

preserve_allure_history() {
  local history_file="$1"
  local output_dir="$2"

  if [[ -f "$history_file" && -d "$output_dir" ]]; then
    cp "$history_file" "${output_dir}/history.jsonl"
  fi
}

generate_allure_report() {
  local history_subpath="$1"
  local history_file="$2"
  local config_path="$3"
  local output_dir="$4"
  local empty_message="$5"
  shift 5

  local existing_dirs=()
  local dir
  for dir in "$@"; do
    if dir_has_files "$dir"; then
      existing_dirs+=("$dir")
    fi
  done

  if (( ${#existing_dirs[@]} == 0 )); then
    echo "$empty_message"
    return 0
  fi

  fetch_allure_history "$history_subpath" "$history_file"
  ./node_modules/.bin/allure generate "${existing_dirs[@]}" --clean --config "$config_path" --output "$output_dir"
  preserve_allure_history "$history_file" "$output_dir"
}
