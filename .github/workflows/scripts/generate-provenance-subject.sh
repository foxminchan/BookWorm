#!/usr/bin/env bash
set -euo pipefail

archive=$(find . -maxdepth 1 -name 'BookWorm-*.tar.gz' -type f -print -quit)
if [[ -z "$archive" ]]; then
  echo "::error::No source archive found matching BookWorm-*.tar.gz"
  exit 1
fi

echo "digests=$(sha256sum "$archive" | base64 -w0)" >> "$GITHUB_OUTPUT"
