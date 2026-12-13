package route

import (
	"encoding/json"
	"errors"
	"log/slog"
	"math"
	"net/http"
	"os"
	"strings"
)

const (
	appName       = "storefront"
	maxVitalBytes = 16 << 10
)

type vitalMetric struct {
	ID             string  `json:"id"`
	Name           string  `json:"name"`
	Value          float64 `json:"value"`
	Rating         string  `json:"rating,omitempty"`
	NavigationType string  `json:"navigationType,omitempty"`
	Path           string  `json:"path,omitempty"`
}

var (
	logger                  = slog.New(slog.NewJSONHandler(os.Stdout, nil))
	acceptedResponsePayload = []byte("{\"status\":\"accepted\"}\n")
)

// POST ingests client Web Vitals beacons without waking Node.js SSR workers.
func POST(w http.ResponseWriter, r *http.Request) {
	r.Body = http.MaxBytesReader(w, r.Body, maxVitalBytes)

	var metric vitalMetric
	if err := json.NewDecoder(r.Body).Decode(&metric); err != nil {
		var maxBytesErr *http.MaxBytesError
		if errors.As(err, &maxBytesErr) {
			http.Error(w, "Web Vitals payload too large", http.StatusRequestEntityTooLarge)
			return
		}
		http.Error(w, "Invalid Web Vitals payload", http.StatusBadRequest)
		return
	}

	metric.Name = strings.TrimSpace(metric.Name)
	if metric.Name == "" || math.IsNaN(metric.Value) || math.IsInf(metric.Value, 0) || metric.Value < 0 {
		http.Error(w, "Missing or invalid metric fields", http.StatusBadRequest)
		return
	}

	logger.InfoContext(
		r.Context(),
		"web_vital",
		slog.String("app", appName),
		slog.String("id", metric.ID),
		slog.String("name", metric.Name),
		slog.Float64("value", metric.Value),
		slog.String("rating", metric.Rating),
		slog.String("navigationType", metric.NavigationType),
		slog.String("path", metric.Path),
	)

	w.Header().Set("Content-Type", "application/json")
	w.Header().Set("Cache-Control", "no-store")
	w.Header().Set("X-Content-Type-Options", "nosniff")
	w.WriteHeader(http.StatusAccepted)
	if _, err := w.Write(acceptedResponsePayload); err != nil {
		logger.ErrorContext(r.Context(), "failed to write vitals response", "error", err)
	}
}
