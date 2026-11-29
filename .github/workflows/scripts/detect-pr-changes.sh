#!/usr/bin/env bash
set -euo pipefail

changed=$(gh api "repos/${REPOSITORY}/pulls/${PR_NUMBER}/files" --paginate --jq '.[].filename')
backend=false
frontend=false

while IFS= read -r file; do
  [[ -z "$file" ]] && continue
  case "$file" in
    src/Clients/*) frontend=true ;;
    .github/workflows/*|.github/actions/*) backend=true; frontend=true ;;
    src/*|tests/*|Directory.*|global.json|Versions.props|.config/*|BookWorm.slnx|aspire.config.json) backend=true ;;
    *) echo "Ignoring unmatched path: $file" ;;
  esac
  if [[ "$backend" == "true" && "$frontend" == "true" ]]; then
    break
  fi
done <<< "$changed"

{
  echo "backend=$backend"
  echo "frontend=$frontend"
} >> "$GITHUB_OUTPUT"
