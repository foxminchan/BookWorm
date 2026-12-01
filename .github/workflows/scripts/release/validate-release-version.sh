#!/usr/bin/env bash
set -euo pipefail

: "${VERSION:?VERSION is required}"

if [[ ! "$VERSION" =~ ^(v[0-9]+\.[0-9]+\.[0-9]+(-[a-zA-Z0-9.]+)?|dotnet[0-9]+\.[0-9]+)$ ]]; then
  echo "::error::Version must match semver format (e.g., v1.0.0, v1.0.0-rc.1, or dotnet8.0)"
  exit 1
fi
