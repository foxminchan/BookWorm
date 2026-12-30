// Package export provides shared CSV streaming export helpers for backoffice API routes.
package export

import (
	"bytes"
	"context"
	"encoding/csv"
	"encoding/json"
	"errors"
	"fmt"
	"io"
	"log/slog"
	"net/http"
	"net/url"
	"os"
	"time"

	"github.com/foxminchan/BookWorm/clients/internal/request"
)

const (
	exportTimeout        = 30 * time.Second
	maxUpstreamBodyBytes = 16 << 20
	maxErrorDrainBytes   = 4 << 10
	csvFlushBatchSize    = 50
	headerContentType    = "Content-Type"
	mediaTypeJSON        = "application/json"
)

// Config defines how a JSON upstream list endpoint is fetched and streamed as CSV.
type Config[T any] struct {
	ResourceName     string
	UpstreamPath     string
	Method           string
	AllowedQueryKeys []string
	BuildBody        func(url.Values) ([]byte, error)
	Filename         string
	CSVHeaders       []string
	FormatRow        func(T) []string
}

type jsonErrorResponse struct {
	Error string `json:"error"`
}

type upstreamError struct {
	status    int
	publicMsg string
	err       error
}

func (e *upstreamError) Error() string {
	return fmt.Sprintf("%s (status %d): %v", e.publicMsg, e.status, e.err)
}

func (e *upstreamError) Unwrap() error {
	return e.err
}

var (
	logger       = slog.New(slog.NewJSONHandler(os.Stdout, nil))
	exportClient = &http.Client{Timeout: exportTimeout}
)

// SanitizeCSVCell prevents spreadsheet formula injection when opened in Excel/Sheets.
func SanitizeCSVCell(value string) string {
	if value == "" {
		return ""
	}
	switch value[0] {
	case '=', '+', '-', '@', '\t', '\r', '\n':
		return "'" + value
	default:
		return value
	}
}

func writeJSONError(ctx context.Context, w http.ResponseWriter, status int, message string) {
	payload, err := json.Marshal(jsonErrorResponse{Error: message})
	if err != nil {
		logger.ErrorContext(ctx, "failed to marshal error response", "error", err)
		http.Error(w, "Internal server error", http.StatusInternalServerError)
		return
	}

	w.Header().Set(headerContentType, mediaTypeJSON)
	w.Header().Set("Cache-Control", "no-store")
	w.Header().Set("X-Content-Type-Options", "nosniff")
	w.WriteHeader(status)
	if _, err := w.Write(payload); err != nil {
		logger.ErrorContext(ctx, "failed to write error response", "error", err)
	}
}

func buildTargetURL(gatewayURL, upstreamPath string, allowedKeys []string, srcQuery url.Values, hasBodyBuilder bool) (string, error) {
	target, err := url.Parse(gatewayURL + upstreamPath)
	if err != nil {
		return "", fmt.Errorf("parsing gateway url: %w", err)
	}

	if hasBodyBuilder {
		return target.String(), nil
	}

	dstQuery := target.Query()
	for _, key := range allowedKeys {
		if val := srcQuery.Get(key); val != "" {
			dstQuery.Set(key, val)
		}
	}
	if dstQuery.Get("pageSize") == "" {
		dstQuery.Set("pageSize", "100")
	}
	target.RawQuery = dstQuery.Encode()
	return target.String(), nil
}

type fetchRequest struct {
	resourceName string
	method       string
	targetURL    string
	bodyPayload  []byte
	authHeader   string
	traceparent  string
	tracestate   string
}

func fetchRecords[T any](ctx context.Context, reqParams fetchRequest) ([]T, error) {
	var bodyReader io.Reader
	if reqParams.bodyPayload != nil {
		bodyReader = bytes.NewReader(reqParams.bodyPayload)
	}

	req, err := http.NewRequestWithContext(ctx, reqParams.method, reqParams.targetURL, bodyReader)
	if err != nil {
		return nil, &upstreamError{
			status:    http.StatusInternalServerError,
			publicMsg: "Failed to build upstream request",
			err:       fmt.Errorf("building %s request: %w", reqParams.resourceName, err),
		}
	}
	if reqParams.authHeader != "" {
		req.Header.Set("Authorization", reqParams.authHeader)
	}
	if reqParams.bodyPayload != nil {
		req.Header.Set(headerContentType, mediaTypeJSON)
	}
	if reqParams.traceparent != "" {
		req.Header.Set("traceparent", reqParams.traceparent)
	}
	if reqParams.tracestate != "" {
		req.Header.Set("tracestate", reqParams.tracestate)
	}
	req.Header.Set("Accept", mediaTypeJSON)

	resp, err := exportClient.Do(req)
	if err != nil {
		return nil, &upstreamError{
			status:    http.StatusBadGateway,
			publicMsg: "Upstream service unavailable",
			err:       fmt.Errorf("executing %s request: %w", reqParams.resourceName, err),
		}
	}
	defer func() {
		_, _ = io.Copy(io.Discard, io.LimitReader(resp.Body, maxErrorDrainBytes))
		if closeErr := resp.Body.Close(); closeErr != nil {
			logger.WarnContext(ctx, "failed to close upstream response body", "resource", reqParams.resourceName, "error", closeErr)
		}
	}()

	if resp.StatusCode < http.StatusOK || resp.StatusCode >= http.StatusMultipleChoices {
		return nil, &upstreamError{
			status:    resp.StatusCode,
			publicMsg: "Upstream service returned " + resp.Status,
			err:       fmt.Errorf("unexpected %s status %d", reqParams.resourceName, resp.StatusCode),
		}
	}

	body, err := io.ReadAll(io.LimitReader(resp.Body, maxUpstreamBodyBytes+1))
	if err != nil {
		return nil, &upstreamError{
			status:    http.StatusBadGateway,
			publicMsg: "Failed to read upstream response",
			err:       fmt.Errorf("reading %s response: %w", reqParams.resourceName, err),
		}
	}
	if len(body) > maxUpstreamBodyBytes {
		return nil, &upstreamError{
			status:    http.StatusBadGateway,
			publicMsg: "Upstream response exceeded size limit",
			err:       fmt.Errorf("%s response exceeded max body size", reqParams.resourceName),
		}
	}

	var paged struct {
		Items []T `json:"items"`
	}
	if err := json.Unmarshal(body, &paged); err == nil && paged.Items != nil {
		return paged.Items, nil
	}

	records := []T{}
	if err := json.Unmarshal(body, &records); err != nil {
		return nil, &upstreamError{
			status:    http.StatusBadGateway,
			publicMsg: "Unexpected upstream payload",
			err:       fmt.Errorf("decoding %s payload: %w", reqParams.resourceName, err),
		}
	}
	return records, nil
}

func writeCSV[T any](ctx context.Context, w http.ResponseWriter, cfg Config[T], records []T) {
	w.Header().Set(headerContentType, "text/csv; charset=utf-8")
	w.Header().Set("Content-Disposition", fmt.Sprintf(`attachment; filename="%s"`, cfg.Filename))
	w.Header().Set("Cache-Control", "no-store")
	w.Header().Set("X-Content-Type-Options", "nosniff")

	cw := csv.NewWriter(w)
	if err := cw.Write(cfg.CSVHeaders); err != nil {
		logger.ErrorContext(ctx, "failed to write csv header", "resource", cfg.ResourceName, "error", err)
		return
	}

	flusher, canFlush := w.(http.Flusher)
	for i, record := range records {
		if err := cw.Write(cfg.FormatRow(record)); err != nil {
			logger.ErrorContext(ctx, "failed to write csv row", "resource", cfg.ResourceName, "error", err)
			return
		}
		if canFlush && (i+1)%csvFlushBatchSize == 0 {
			cw.Flush()
			if err := cw.Error(); err != nil {
				logger.ErrorContext(ctx, "failed to flush csv batch", "resource", cfg.ResourceName, "error", err)
				return
			}
			flusher.Flush()
		}
	}

	cw.Flush()
	if err := cw.Error(); err != nil {
		logger.ErrorContext(ctx, "failed to flush csv", "resource", cfg.ResourceName, "error", err)
	}
}

// StreamCSV authenticates the request, fetches upstream records, and streams them as CSV.
func StreamCSV[T any](w http.ResponseWriter, r *http.Request, cfg Config[T]) {
	ctx := r.Context()
	authHeader := r.Header.Get("Authorization")
	if authHeader == "" {
		writeJSONError(ctx, w, http.StatusUnauthorized, "Authentication required")
		return
	}

	gatewayURL := request.ResolveGatewayURL()
	if gatewayURL == "" {
		writeJSONError(ctx, w, http.StatusServiceUnavailable, "Gateway URL not configured")
		return
	}

	var bodyPayload []byte
	if cfg.BuildBody != nil {
		var err error
		bodyPayload, err = cfg.BuildBody(r.URL.Query())
		if err != nil {
			logger.ErrorContext(ctx, "failed to build request body", "resource", cfg.ResourceName, "error", err)
			writeJSONError(ctx, w, http.StatusBadRequest, "Invalid export filter parameters")
			return
		}
	}

	targetURL, err := buildTargetURL(gatewayURL, cfg.UpstreamPath, cfg.AllowedQueryKeys, r.URL.Query(), cfg.BuildBody != nil)
	if err != nil {
		logger.ErrorContext(ctx, "failed to build target url", "resource", cfg.ResourceName, "error", err)
		writeJSONError(ctx, w, http.StatusInternalServerError, "Invalid gateway URL")
		return
	}

	method := cfg.Method
	if method == "" {
		method = http.MethodGet
	}

	records, err := fetchRecords[T](ctx, fetchRequest{
		resourceName: cfg.ResourceName,
		method:       method,
		targetURL:    targetURL,
		bodyPayload:  bodyPayload,
		authHeader:   authHeader,
		traceparent:  r.Header.Get("traceparent"),
		tracestate:   r.Header.Get("tracestate"),
	})
	if err != nil {
		logger.ErrorContext(ctx, "export failed", "resource", cfg.ResourceName, "error", err)
		var upErr *upstreamError
		if errors.As(err, &upErr) {
			writeJSONError(ctx, w, upErr.status, upErr.publicMsg)
			return
		}
		writeJSONError(ctx, w, http.StatusBadGateway, "Upstream service unavailable")
		return
	}

	writeCSV(ctx, w, cfg, records)
}
