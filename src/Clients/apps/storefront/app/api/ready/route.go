package route

import (
	"net/http"

	"github.com/foxminchan/BookWorm/clients/internal/api"
)

// GET checks downstream readiness (YARP gateway) for Aspire and container orchestration.
func GET(w http.ResponseWriter, r *http.Request) {
	api.ReadyGET(w, r)
}
