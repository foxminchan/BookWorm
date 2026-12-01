#!/usr/bin/env bash
set -euo pipefail

: "${REPOSITORY:?REPOSITORY is required}"
: "${PR_NUMBER:?PR_NUMBER is required}"
: "${GITHUB_OUTPUT:?GITHUB_OUTPUT is required}"

changed=$(gh api "repos/${REPOSITORY}/pulls/${PR_NUMBER}/files" --paginate --jq '.[].filename')
backend=false
frontend=false

if [[ -n "$changed" ]]; then
  while IFS= read -r file; do
    case "$file" in
      src/Clients/*) frontend=true ;;
      .github/workflows/*|.github/actions/*)
        backend=true
        frontend=true
        ;;
      src/*|tests/*|Directory.*|global.json|Versions.props|.config/*|BookWorm.slnx|aspire.config.json)
        backend=true
        ;;
      *) echo "Ignoring unmatched path: $file" ;;
    esac
  done <<< "$changed"
fi

{
  echo "backend=$backend"
  echo "frontend=$frontend"
} >> "$GITHUB_OUTPUT"
