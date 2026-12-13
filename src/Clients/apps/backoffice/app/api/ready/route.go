package route

import (
	"context"
	"encoding/json"
	"net/http"
	"os"
	"strings"
	"sync"
	"time"
)

type checkResult struct {
	Status     string `json:"status"`
	StatusCode int    `json:"statusCode,omitempty"`
	LatencyMs  int64  `json:"latencyMs,omitempty"`
	Reason     string `json:"reason,omitempty"`
}

var probeClient = &http.Client{
	Timeout: 3 * time.Second,
}

func resolveGatewayURL() string {
	if v := strings.TrimSpace(os.Getenv("NEXT_PUBLIC_GATEWAY_HTTPS")); v != "" {
		return strings.TrimRight(v, "/")
	}
	if v := strings.TrimSpace(os.Getenv("NEXT_PUBLIC_GATEWAY_HTTP")); v != "" {
		return strings.TrimRight(v, "/")
	}
	return ""
}

func probeEndpoint(ctx context.Context, url string) checkResult {
	start := time.Now()
	req, err := http.NewRequestWithContext(ctx, http.MethodGet, url, nil)
	if err != nil {
		return checkResult{Status: "unhealthy", Reason: err.Error()}
	}

	resp, err := probeClient.Do(req)
	latency := time.Since(start).Milliseconds()
	if err != nil {
		return checkResult{Status: "unhealthy", LatencyMs: latency, Reason: err.Error()}
	}
	defer resp.Body.Close()

	if resp.StatusCode >= 200 && resp.StatusCode < 300 {
		return checkResult{Status: "ok", StatusCode: resp.StatusCode, LatencyMs: latency}
	}
	return checkResult{Status: "unhealthy", StatusCode: resp.StatusCode, LatencyMs: latency}
}

// GET checks downstream readiness (YARP gateway) for Aspire and container orchestration.
func GET(w http.ResponseWriter, r *http.Request) {
	ctx, cancel := context.WithTimeout(r.Context(), 3*time.Second)
	defer cancel()

	checks := make(map[string]checkResult)
	var mu sync.Mutex
	var wg sync.WaitGroup

	gatewayURL := resolveGatewayURL()
	if gatewayURL == "" {
		checks["gateway"] = checkResult{
			Status: "skipped",
			Reason: "gateway URL not configured",
		}
	} else {
		wg.Add(1)
		go func() {
			defer wg.Done()
			res := probeEndpoint(ctx, gatewayURL+"/health")
			mu.Lock()
			checks["gateway"] = res
			mu.Unlock()
		}()
	}

	wg.Wait()

	overall := "ok"
	statusCode := http.StatusOK
	for _, c := range checks {
		if c.Status == "unhealthy" {
			overall = "degraded"
			statusCode = http.StatusServiceUnavailable
			break
		}
	}

	w.Header().Set("Content-Type", "application/json")
	w.Header().Set("Cache-Control", "no-store")
	w.WriteHeader(statusCode)
	_ = json.NewEncoder(w).Encode(map[string]any{
		"status": overall,
		"checks": checks,
	})
}
