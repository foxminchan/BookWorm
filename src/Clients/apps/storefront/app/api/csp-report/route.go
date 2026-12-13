package route

import (
	"cmp"
	"encoding/json"
	"errors"
	"log/slog"
	"net/http"
	"os"
)

const (
	appName        = "storefront"
	maxReportBytes = 64 << 10
)

type cspLegacyEnvelope struct {
	Report struct {
		DocumentURI        string `json:"document-uri"`
		BlockedURI         string `json:"blocked-uri"`
		ViolatedDirective  string `json:"violated-directive"`
		EffectiveDirective string `json:"effective-directive"`
	} `json:"csp-report"`
}

var logger = slog.New(slog.NewJSONHandler(os.Stdout, nil))

// POST ingests browser CSP violation reports (legacy csp-report and Reporting API JSON).
func POST(w http.ResponseWriter, r *http.Request) {
	r.Body = http.MaxBytesReader(w, r.Body, maxReportBytes)

	var raw json.RawMessage
	if err := json.NewDecoder(r.Body).Decode(&raw); err != nil {
		var maxBytesErr *http.MaxBytesError
		if errors.As(err, &maxBytesErr) {
			http.Error(w, "CSP report payload too large", http.StatusRequestEntityTooLarge)
			return
		}
		http.Error(w, "Invalid CSP report payload", http.StatusBadRequest)
		return
	}

	var legacy cspLegacyEnvelope
	if err := json.Unmarshal(raw, &legacy); err == nil {
		directive := cmp.Or(legacy.Report.ViolatedDirective, legacy.Report.EffectiveDirective)
		if directive != "" {
			logger.WarnContext(
				r.Context(),
				"csp_violation",
				slog.String("app", appName),
				slog.String("documentUri", legacy.Report.DocumentURI),
				slog.String("blockedUri", legacy.Report.BlockedURI),
				slog.String("directive", directive),
			)
			w.WriteHeader(http.StatusNoContent)
			return
		}
	}

	logger.WarnContext(
		r.Context(),
		"csp_violation",
		slog.String("app", appName),
		slog.Any("payload", raw),
	)
	w.WriteHeader(http.StatusNoContent)
}
