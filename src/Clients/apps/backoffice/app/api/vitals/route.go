package route

import (
	"encoding/json"
	"log"
	"net/http"
	"strings"
)

type vitalMetric struct {
	ID             string  `json:"id"`
	Name           string  `json:"name"`
	Value          float64 `json:"value"`
	Rating         string  `json:"rating,omitempty"`
	NavigationType string  `json:"navigationType,omitempty"`
	Path           string  `json:"path,omitempty"`
}

// POST ingests client Web Vitals beacons without waking Node.js SSR workers.
func POST(w http.ResponseWriter, r *http.Request) {
	r.Body = http.MaxBytesReader(w, r.Body, 16<<10)

	var metric vitalMetric
	if err := json.NewDecoder(r.Body).Decode(&metric); err != nil {
		http.Error(w, "Invalid Web Vitals payload", http.StatusBadRequest)
		return
	}

	metric.Name = strings.TrimSpace(metric.Name)
	if metric.Name == "" || metric.Value < 0 {
		http.Error(w, "Missing or invalid metric fields", http.StatusBadRequest)
		return
	}

	log.Printf(
		`{"event":"web_vital","app":"backoffice","id":%q,"name":%q,"value":%.3f,"rating":%q,"path":%q}`,
		metric.ID,
		metric.Name,
		metric.Value,
		metric.Rating,
		metric.Path,
	)

	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusAccepted)
	_ = json.NewEncoder(w).Encode(map[string]string{"status": "accepted"})
}
