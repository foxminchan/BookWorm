#!/usr/bin/env bash
set -euo pipefail

if [[ -z "${AZURE_RESOURCE_GROUP:-}" ]]; then
  echo "AZURE_RESOURCE_GROUP is required for this GitHub Environment." >&2
  exit 1
fi

missing=()
for name in EMAIL_SMTP_ENDPOINT EMAIL_SMTP_USERNAME EMAIL_SMTP_PASSWORD EMAIL_SENDER_ADDRESS KAFKA_BROKER QDRANT_CLOUD_CONNECTION; do
  if [[ -z "${!name:-}" ]]; then
    missing+=("$name")
  fi
done

if (( ${#missing[@]} > 0 )); then
  printf '::error::Missing required GitHub Environment variables or secrets: %s\n' "${missing[*]}"
  exit 1
fi
