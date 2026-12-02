#!/usr/bin/env bash
set -euo pipefail

shopt -s globstar nullglob
xml_files=(test-results/**/*.xml)

if (( ${#xml_files[@]} == 0 )); then
  echo "No backend coverage XML files found."
  exit 0
fi

dotnet tool install --global dotnet-reportgenerator-globaltool
export PATH="$PATH:$HOME/.dotnet/tools"

reportgenerator \
  -reports:"test-results/**/*.xml" \
  -targetdir:"coverage-backend" \
  -reporttypes:"Html;JsonSummary"
