#!/usr/bin/env bash
set -euo pipefail

normalize() {
  local file="$1"
  sed -e 's/\r$//' -e 's/{ }/{}/g' "$file"
}

check_pair() {
  local name="$1"
  local src="$2"
  local dst="$3"

  if [[ ! -f "$src" ]]; then
    echo "::error title=Missing OpenAPI file ($name)::$src does not exist"
    return 1
  fi

  if [[ ! -f "$dst" ]]; then
    echo "::error title=Missing OpenAPI file ($name)::$dst does not exist"
    return 1
  fi

  if ! diff -u <(normalize "$src") <(normalize "$dst"); then
    echo "::error title=OpenAPI drift ($name)::$src differs from $dst"
    return 1
  fi

  echo "OK: $name"
}

failed=0

check_service() {
  local service="$1"
  local docs_path="$2"
  local client_name="${service,,}"
  local service_spec="src/Services/${service}/BookWorm.${service}/openapi.yaml"

  check_pair "${service} (service vs docs)" "$service_spec" "$docs_path" || failed=1
  check_pair "${service} (service vs client)" "$service_spec" "src/Clients/packages/api-client/specs/${client_name}.openapi.yaml" || failed=1
}

check_service "Basket"   "docs/domains/BookWorm/subdomains/Shopping/systems/cart-system/services/BasketAPI/openapi-v1.yml"
check_service "Catalog"  "docs/domains/BookWorm/subdomains/Catalog/systems/product-catalog-system/services/CatalogAPI/openapi-v1.yml"
check_service "Ordering" "docs/domains/BookWorm/subdomains/Ordering/systems/order-system/services/OrderAPI/openapi-v1.yaml"
check_service "Rating"   "docs/domains/BookWorm/subdomains/Reviews/systems/rating-system/services/RatingAPI/openapi-v1.yaml"

check_pair "Ordering.WebHooks (service vs docs)" "src/Services/Ordering/BookWorm.Ordering.WebHooks/openapi.yaml" "docs/domains/BookWorm/subdomains/Ordering/systems/order-system/services/OrderWebHooks/openapi-v1.yaml" || failed=1
check_pair "Ordering.WebHooks (service vs client)" "src/Services/Ordering/BookWorm.Ordering.WebHooks/openapi.yaml" "src/Clients/packages/api-client/specs/ordering-webhooks.openapi.yaml" || failed=1

exit "$failed"
