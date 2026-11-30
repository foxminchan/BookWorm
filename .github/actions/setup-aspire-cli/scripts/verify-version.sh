#!/usr/bin/env bash
set -euo pipefail

: "${EXPECTED_ASPIRE_CLI_VERSION:?EXPECTED_ASPIRE_CLI_VERSION is required}"

installed_version="$(aspire --version)"
case "${installed_version}" in
  "${EXPECTED_ASPIRE_CLI_VERSION}"|"${EXPECTED_ASPIRE_CLI_VERSION}"+*) ;;
  *)
    echo "::error::Expected Aspire CLI version ${EXPECTED_ASPIRE_CLI_VERSION}, but found ${installed_version}."
    exit 1
    ;;
esac
