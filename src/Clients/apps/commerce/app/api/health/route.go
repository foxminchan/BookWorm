package route

import (
	"encoding/json"
	"net/http"
)

// GET handles lightweight readiness/liveness probes for Aspire and Azure Container Apps.
func GET(w http.ResponseWriter, _ *http.Request) {
	w.Header().Set("Content-Type", "application/json")
	_ = json.NewEncoder(w).Encode(map[string]string{"status": "ok"})
}
