#!/usr/bin/env bash
set -euo pipefail

against_target=""

if [[ -n "${BASE_REF:-}" ]]; then
  git fetch --no-tags --depth=1 origin "${BASE_REF}:${BASE_REF}"
  against_target="branch=${BASE_REF}"
elif [[ -n "${BEFORE_SHA:-}" && "${BEFORE_SHA}" != "0000000000000000000000000000000000000000" ]]; then
  git fetch --no-tags --depth=1 origin "${BEFORE_SHA}"
  against_target="commit=${BEFORE_SHA}"
else
  exit 0
fi

protos=(
  "src/Services/Basket/BookWorm.Basket/Grpc/Protos"
  "src/Services/Catalog/BookWorm.Catalog/Grpc/Protos"
)

for proto_dir in "${protos[@]}"; do
  buf breaking "${proto_dir}" --against ".git#${against_target},subdir=${proto_dir}"
done
