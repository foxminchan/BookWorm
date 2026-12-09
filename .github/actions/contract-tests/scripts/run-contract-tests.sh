#!/usr/bin/env bash
set -euo pipefail

rm -rf tests/pacts
mkdir -p tests/pacts

mapfile -d '' contract_projects < <(
  find src/Services -type f -name '*.ContractTests.csproj' -print0 | sort -z
)

if (( ${#contract_projects[@]} == 0 )); then
  echo "No contract test projects found."
  exit 0
fi

for project in "${contract_projects[@]}"; do
  dotnet build "$project" --no-restore
done

for project in "${contract_projects[@]}"; do
  dotnet test "$project" --no-build --ignore-exit-code 8 --treenode-filter '/*/*/*/*[Category=PactConsumer]'
done

for project in "${contract_projects[@]}"; do
  dotnet test "$project" --no-build --ignore-exit-code 8 --treenode-filter '/*/*/*/*[Category=PactProvider]'
done
