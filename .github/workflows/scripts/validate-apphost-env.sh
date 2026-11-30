#!/usr/bin/env bash
set -euo pipefail

required_vars=(
  AZURE_RESOURCE_GROUP
  EMAIL_SMTP_ENDPOINT
  EMAIL_SMTP_USERNAME
  EMAIL_SMTP_PASSWORD
  EMAIL_SENDER_ADDRESS
  KAFKA_BROKER
  QDRANT_CLOUD_CONNECTION
)

missing=()
for name in "${required_vars[@]}"; do
  if [[ -z "${!name:-}" ]]; then
    missing+=("$name")
  fi
done

if (( ${#missing[@]} > 0 )); then
  printf '::error::Missing required GitHub Environment variables or secrets: %s\n' "${missing[*]}"
  exit 1
fi
