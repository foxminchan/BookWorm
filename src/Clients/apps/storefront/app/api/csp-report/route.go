package route

import (
	"net/http"

	"github.com/foxminchan/BookWorm/clients/internal/api"
)

var postHandler = api.NewCSPReportPOST("storefront")

// POST ingests browser CSP violation reports (legacy csp-report and Reporting API JSON).
func POST(w http.ResponseWriter, r *http.Request) {
	postHandler(w, r)
}
