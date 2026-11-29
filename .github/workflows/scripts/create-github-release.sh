#!/usr/bin/env bash
set -euo pipefail

args=(
  release create "$VERSION"
  --title "$VERSION"
  --generate-notes
)

if [[ "${PRERELEASE:-false}" == "true" ]]; then
  args+=(--prerelease)
fi

args+=(
  "BookWorm-${VERSION}.tar.gz"
  "BookWorm-${VERSION}.tar.gz.sha256"
)

gh "${args[@]}"
