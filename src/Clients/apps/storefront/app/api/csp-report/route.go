package route

import (
	"encoding/json"
	"log"
	"net/http"
)

type cspLegacyEnvelope struct {
	Report struct {
		DocumentURI        string `json:"document-uri"`
		BlockedURI         string `json:"blocked-uri"`
		ViolatedDirective  string `json:"violated-directive"`
		EffectiveDirective string `json:"effective-directive"`
	} `json:"csp-report"`
}

// POST ingests browser CSP violation reports (legacy csp-report and Reporting API JSON).
func POST(w http.ResponseWriter, r *http.Request) {
	r.Body = http.MaxBytesReader(w, r.Body, 64<<10)

	var raw json.RawMessage
	if err := json.NewDecoder(r.Body).Decode(&raw); err != nil {
		http.Error(w, "Invalid CSP report payload", http.StatusBadRequest)
		return
	}

	var legacy cspLegacyEnvelope
	if err := json.Unmarshal(raw, &legacy); err == nil && legacy.Report.ViolatedDirective != "" {
		log.Printf(
			`{"event":"csp_violation","app":"storefront","documentUri":%q,"blockedUri":%q,"directive":%q}`,
			legacy.Report.DocumentURI,
			legacy.Report.BlockedURI,
			legacy.Report.ViolatedDirective,
		)
	} else {
		log.Printf(`{"event":"csp_violation","app":"storefront","payload":%s}`, string(raw))
	}

	w.WriteHeader(http.StatusNoContent)
}
