package route

import (
	"log/slog"
	"net/http"
	"os"
)

var (
	logger                = slog.New(slog.NewJSONHandler(os.Stdout, nil))
	healthResponsePayload = []byte("{\"status\":\"ok\"}\n")
)

// GET handles lightweight readiness/liveness probes for Aspire and Azure Container Apps.
func GET(w http.ResponseWriter, r *http.Request) {
	w.Header().Set("Content-Type", "application/json")
	w.Header().Set("Cache-Control", "no-store")
	w.Header().Set("X-Content-Type-Options", "nosniff")
	w.WriteHeader(http.StatusOK)

	if _, err := w.Write(healthResponsePayload); err != nil {
		logger.ErrorContext(r.Context(), "failed to write health response", "error", err)
	}
}
