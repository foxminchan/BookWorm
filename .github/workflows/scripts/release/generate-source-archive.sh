#!/usr/bin/env bash
set -euo pipefail

: "${VERSION:?VERSION is required}"

archive="BookWorm-${VERSION}.tar.gz"
git archive \
  --format=tar.gz \
  --prefix="BookWorm-${VERSION}/" \
  HEAD \
  > "$archive"

if [[ "${GENERATE_SHA256:-false}" == "true" ]]; then
  sha256sum "$archive" > "${archive}.sha256"
fi
