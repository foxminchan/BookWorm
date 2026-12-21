#!/usr/bin/env bash
set -euo pipefail

: "${VERSION:?VERSION is required}"

archive="BookWorm-${VERSION}.tar.gz"
checksum="${archive}.sha256"
bundle="${archive}.sigstore.json"

if [[ -n "${BUNDLE_PATH:-}" && -f "$BUNDLE_PATH" ]]; then
  cp "$BUNDLE_PATH" "$bundle"
fi

for file in "$archive" "$checksum" "$bundle"; do
  if [[ ! -f "$file" ]]; then
    echo "::error::Missing release artifact: $file"
    exit 1
  fi
done

args=(
  "$VERSION"
  --title "$VERSION"
  --generate-notes
)

if [[ "${PRERELEASE:-false}" == "true" ]]; then
  args+=(--prerelease)
fi

args+=("$archive" "$checksum" "$bundle")

gh release create "${args[@]}"
