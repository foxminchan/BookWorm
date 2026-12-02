#!/usr/bin/env bash
set -euo pipefail

tunit_dir="docs/dist/reports/tunit"
mkdir -p "$tunit_dir"

find "$tunit_dir" -type f -name '*.html' \
  | sed "s|^${tunit_dir}/||" \
  | LC_ALL=C sort \
  | jq -R -s '
      split("\n")
      | map(select(length > 0))
      | map({
          name: (split("/") | last | sub("\\.html$"; "")),
          path: ("/reports/tunit/" + .)
        })
    ' > "${tunit_dir}/manifest.json"
