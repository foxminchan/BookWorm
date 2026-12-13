package route

import (
	"cmp"
	"context"
	"encoding/json"
	"io"
	"log/slog"
	"net/http"
	"os"
	"strings"
	"time"
)

const (
	probeTimeout       = 3 * time.Second
	maxProbeDrainBytes = 4 << 10
)

type checkResult struct {
	Status     string `json:"status"`
	StatusCode int    `json:"statusCode,omitempty"`
	LatencyMs  int64  `json:"latencyMs,omitempty"`
	Reason     string `json:"reason,omitempty"`
}

type readyResponse struct {
	Status string                 `json:"status"`
	Checks map[string]checkResult `json:"checks"`
}

var (
	logger = slog.New(slog.NewJSONHandler(os.Stdout, nil))

	probeClient = &http.Client{
		Timeout: probeTimeout,
	}
)

func resolveGatewayURL() string {
	raw := cmp.Or(
		strings.TrimSpace(os.Getenv("NEXT_PUBLIC_GATEWAY_HTTPS")),
		strings.TrimSpace(os.Getenv("NEXT_PUBLIC_GATEWAY_HTTP")),
	)
	return strings.TrimRight(raw, "/")
}

func probeEndpoint(ctx context.Context, targetURL string) checkResult {
	start := time.Now()
	req, err := http.NewRequestWithContext(ctx, http.MethodGet, targetURL, nil)
	if err != nil {
		logger.WarnContext(ctx, "failed to build readiness probe request", "error", err)
		return checkResult{Status: "unhealthy", Reason: "invalid gateway url"}
	}

	resp, err := probeClient.Do(req)
	latency := time.Since(start).Milliseconds()
	if err != nil {
		logger.WarnContext(ctx, "readiness probe request failed", "latencyMs", latency, "error", err)
		return checkResult{Status: "unhealthy", LatencyMs: latency, Reason: "gateway unreachable"}
	}
	defer func() {
		_, _ = io.Copy(io.Discard, io.LimitReader(resp.Body, maxProbeDrainBytes))
		if closeErr := resp.Body.Close(); closeErr != nil {
			logger.WarnContext(ctx, "failed to close readiness probe response body", "error", closeErr)
		}
	}()

	if resp.StatusCode >= http.StatusOK && resp.StatusCode < http.StatusMultipleChoices {
		return checkResult{Status: "ok", StatusCode: resp.StatusCode, LatencyMs: latency}
	}
	return checkResult{
		Status:     "unhealthy",
		StatusCode: resp.StatusCode,
		LatencyMs:  latency,
		Reason:     "unexpected gateway status",
	}
}

// GET checks downstream readiness (YARP gateway) for Aspire and container orchestration.
func GET(w http.ResponseWriter, r *http.Request) {
	ctx, cancel := context.WithTimeout(r.Context(), probeTimeout)
	defer cancel()

	checks := make(map[string]checkResult, 1)
	if gatewayURL := resolveGatewayURL(); gatewayURL == "" {
		checks["gateway"] = checkResult{
			Status: "skipped",
			Reason: "gateway URL not configured",
		}
	} else {
		checks["gateway"] = probeEndpoint(ctx, gatewayURL+"/health")
	}

	overall := "ok"
	statusCode := http.StatusOK
	for _, c := range checks {
		if c.Status == "unhealthy" {
			overall = "degraded"
			statusCode = http.StatusServiceUnavailable
			break
		}
	}

	payload, err := json.Marshal(readyResponse{
		Status: overall,
		Checks: checks,
	})
	if err != nil {
		logger.ErrorContext(ctx, "failed to marshal readiness response", "error", err)
		http.Error(w, "Internal server error", http.StatusInternalServerError)
		return
	}

	w.Header().Set("Content-Type", "application/json")
	w.Header().Set("Cache-Control", "no-store")
	w.Header().Set("X-Content-Type-Options", "nosniff")
	w.WriteHeader(statusCode)
	if _, err := w.Write(payload); err != nil {
		logger.ErrorContext(ctx, "failed to write readiness response", "error", err)
	}
}
