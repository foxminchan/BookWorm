// Package api provides shared Next.js Go route handlers for health, readiness,
// Web Vitals ingestion, and CSP violation reporting across BookWorm apps.
package api

import (
	"cmp"
	"context"
	"encoding/json"
	"errors"
	"io"
	"log/slog"
	"math"
	"net/http"
	"os"
	"strings"
	"time"

	"github.com/foxminchan/BookWorm/clients/internal/request"
)

const (
	probeTimeout       = 3 * time.Second
	maxProbeDrainBytes = 4 << 10
	maxVitalBytes      = 16 << 10
	maxReportBytes     = 64 << 10

	headerContentType         = "Content-Type"
	headerCacheControl        = "Cache-Control"
	headerContentTypeOptions  = "X-Content-Type-Options"
	contentTypeJSON           = "application/json"
	cacheControlNoStore       = "no-store"
	contentTypeOptionsNoSniff = "nosniff"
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

type vitalMetric struct {
	ID             string  `json:"id"`
	Name           string  `json:"name"`
	Value          float64 `json:"value"`
	Rating         string  `json:"rating,omitempty"`
	NavigationType string  `json:"navigationType,omitempty"`
	Path           string  `json:"path,omitempty"`
}

type cspLegacyEnvelope struct {
	Report struct {
		DocumentURI        string `json:"document-uri"`
		BlockedURI         string `json:"blocked-uri"`
		ViolatedDirective  string `json:"violated-directive"`
		EffectiveDirective string `json:"effective-directive"`
	} `json:"csp-report"`
}

var (
	logger                  = slog.New(slog.NewJSONHandler(os.Stdout, nil))
	healthResponsePayload   = []byte("{\"status\":\"ok\"}\n")
	acceptedResponsePayload = []byte("{\"status\":\"accepted\"}\n")
	probeClient             = &http.Client{Timeout: probeTimeout}
)

// HealthGET handles lightweight readiness/liveness probes for Aspire and Azure Container Apps.
func HealthGET(w http.ResponseWriter, r *http.Request) {
	w.Header().Set(headerContentType, contentTypeJSON)
	w.Header().Set(headerCacheControl, cacheControlNoStore)
	w.Header().Set(headerContentTypeOptions, contentTypeOptionsNoSniff)
	w.WriteHeader(http.StatusOK)

	if _, err := w.Write(healthResponsePayload); err != nil {
		logger.ErrorContext(r.Context(), "failed to write health response", "error", err)
	}
}

func probeEndpoint(ctx context.Context, targetURL, traceparent, tracestate string) checkResult {
	start := time.Now()
	req, err := http.NewRequestWithContext(ctx, http.MethodGet, targetURL, nil)
	if err != nil {
		logger.WarnContext(ctx, "failed to build readiness probe request", "error", err)
		return checkResult{Status: "unhealthy", Reason: "invalid gateway url"}
	}
	if traceparent != "" {
		req.Header.Set("traceparent", traceparent)
	}
	if tracestate != "" {
		req.Header.Set("tracestate", tracestate)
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

// ReadyGET checks downstream readiness (YARP gateway) for Aspire and container orchestration.
func ReadyGET(w http.ResponseWriter, r *http.Request) {
	ctx, cancel := context.WithTimeout(r.Context(), probeTimeout)
	defer cancel()

	checks := make(map[string]checkResult, 1)
	if gatewayURL := request.ResolveGatewayURL(); gatewayURL == "" {
		checks["gateway"] = checkResult{
			Status: "skipped",
			Reason: "gateway URL not configured",
		}
	} else {
		checks["gateway"] = probeEndpoint(
			ctx,
			gatewayURL+"/health",
			r.Header.Get("traceparent"),
			r.Header.Get("tracestate"),
		)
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

	w.Header().Set(headerContentType, contentTypeJSON)
	w.Header().Set(headerCacheControl, cacheControlNoStore)
	w.Header().Set(headerContentTypeOptions, contentTypeOptionsNoSniff)
	w.WriteHeader(statusCode)
	if _, err := w.Write(payload); err != nil {
		logger.ErrorContext(ctx, "failed to write readiness response", "error", err)
	}
}

// NewVitalsPOST returns a POST handler that ingests client Web Vitals beacons for appName.
func NewVitalsPOST(appName string) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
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

		w.Header().Set(headerContentType, contentTypeJSON)
		w.Header().Set(headerCacheControl, cacheControlNoStore)
		w.Header().Set(headerContentTypeOptions, contentTypeOptionsNoSniff)
		w.WriteHeader(http.StatusAccepted)
		if _, err := w.Write(acceptedResponsePayload); err != nil {
			logger.ErrorContext(r.Context(), "failed to write vitals response", "error", err)
		}
	}
}

// NewCSPReportPOST returns a POST handler that ingests browser CSP violation reports for appName.
func NewCSPReportPOST(appName string) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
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
}
