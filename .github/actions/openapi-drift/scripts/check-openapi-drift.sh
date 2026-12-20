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

check_pair "Basket (service vs docs)" \
  "src/Services/Basket/BookWorm.Basket/openapi.yaml" \
  "docs/domains/BookWorm/subdomains/Shopping/systems/cart-system/services/BasketAPI/openapi-v1.yml" || failed=1
check_pair "Basket (service vs client)" \
  "src/Services/Basket/BookWorm.Basket/openapi.yaml" \
  "src/Clients/packages/api-client/specs/basket.openapi.yaml" || failed=1

check_pair "Catalog (service vs docs)" \
  "src/Services/Catalog/BookWorm.Catalog/openapi.yaml" \
  "docs/domains/BookWorm/subdomains/Catalog/systems/product-catalog-system/services/CatalogAPI/openapi-v1.yml" || failed=1
check_pair "Catalog (service vs client)" \
  "src/Services/Catalog/BookWorm.Catalog/openapi.yaml" \
  "src/Clients/packages/api-client/specs/catalog.openapi.yaml" || failed=1

check_pair "Ordering (service vs docs)" \
  "src/Services/Ordering/BookWorm.Ordering/openapi.yaml" \
  "docs/domains/BookWorm/subdomains/Ordering/systems/order-system/services/OrderAPI/openapi-v1.yaml" || failed=1
check_pair "Ordering (service vs client)" \
  "src/Services/Ordering/BookWorm.Ordering/openapi.yaml" \
  "src/Clients/packages/api-client/specs/ordering.openapi.yaml" || failed=1

check_pair "Rating (service vs docs)" \
  "src/Services/Rating/BookWorm.Rating/openapi.yaml" \
  "docs/domains/BookWorm/subdomains/Reviews/systems/rating-system/services/RatingAPI/openapi-v1.yaml" || failed=1
check_pair "Rating (service vs client)" \
  "src/Services/Rating/BookWorm.Rating/openapi.yaml" \
  "src/Clients/packages/api-client/specs/rating.openapi.yaml" || failed=1

exit "$failed"
