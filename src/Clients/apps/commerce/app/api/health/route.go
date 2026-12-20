package route

import (
	"net/http"

	"github.com/foxminchan/BookWorm/clients/internal/api"
)

// GET handles lightweight readiness/liveness probes for Aspire and Azure Container Apps.
func GET(w http.ResponseWriter, r *http.Request) {
	api.HealthGET(w, r)
}
