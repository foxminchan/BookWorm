package route

import (
	"net/http"

	"github.com/foxminchan/BookWorm/clients/internal/api"
)

var postHandler = api.NewVitalsPOST("storefront")

// POST ingests client Web Vitals beacons without waking Node.js SSR workers.
func POST(w http.ResponseWriter, r *http.Request) {
	postHandler(w, r)
}
