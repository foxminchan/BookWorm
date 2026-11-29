#!/usr/bin/env bash
set -euo pipefail

archive="BookWorm-${VERSION}.tar.gz"
git archive \
  --format=tar.gz \
  --prefix="BookWorm-${VERSION}/" \
  HEAD \
  > "$archive"

if [[ "${GENERATE_SHA256:-false}" == "true" ]]; then
  sha256sum "$archive" > "${archive}.sha256"
fi
