#!/usr/bin/env bash
set -euo pipefail

installed_version="$(aspire --version)"
case "${installed_version}" in
  "${EXPECTED_ASPIRE_CLI_VERSION}"|"${EXPECTED_ASPIRE_CLI_VERSION}"+*) ;;
  *)
    echo "Expected Aspire CLI version ${EXPECTED_ASPIRE_CLI_VERSION}, but found ${installed_version}." >&2
    exit 1
    ;;
esac
