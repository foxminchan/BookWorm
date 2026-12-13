package route

import (
	"cmp"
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
	"strconv"
	"strings"
	"time"
)

const (
	exportTimeout        = 30 * time.Second
	maxUpstreamBodyBytes = 16 << 20
	csvFlushBatchSize    = 50
)

type orderRecord struct {
	ID     string  `json:"id"`
	Date   string  `json:"date"`
	Total  float64 `json:"total"`
	Status string  `json:"status"`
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
	logger = slog.New(slog.NewJSONHandler(os.Stdout, nil))

	exportClient = &http.Client{
		Timeout: exportTimeout,
	}
)

func resolveGatewayURL() string {
	raw := cmp.Or(
		strings.TrimSpace(os.Getenv("NEXT_PUBLIC_GATEWAY_HTTPS")),
		strings.TrimSpace(os.Getenv("NEXT_PUBLIC_GATEWAY_HTTP")),
	)
	return strings.TrimRight(raw, "/")
}

// sanitizeCSVCell prevents spreadsheet formula injection when opened in Excel/Sheets.
func sanitizeCSVCell(value string) string {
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

	w.Header().Set("Content-Type", "application/json")
	w.Header().Set("Cache-Control", "no-store")
	w.Header().Set("X-Content-Type-Options", "nosniff")
	w.WriteHeader(status)
	if _, err := w.Write(payload); err != nil {
		logger.ErrorContext(ctx, "failed to write error response", "error", err)
	}
}

func buildOrdersTargetURL(gatewayURL string, srcQuery url.Values) (string, error) {
	target, err := url.Parse(gatewayURL + "/ordering/api/v1/orders")
	if err != nil {
		return "", fmt.Errorf("parsing orders gateway url: %w", err)
	}

	dstQuery := target.Query()
	for _, key := range []string{"pageIndex", "pageSize", "status", "buyerId"} {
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

func fetchOrders(
	ctx context.Context,
	targetURL string,
	authHeader string,
	cookieHeader string,
) ([]orderRecord, error) {
	req, err := http.NewRequestWithContext(ctx, http.MethodGet, targetURL, nil)
	if err != nil {
		return nil, &upstreamError{
			status:    http.StatusInternalServerError,
			publicMsg: "Failed to build upstream request",
			err:       fmt.Errorf("building orders request: %w", err),
		}
	}
	if authHeader != "" {
		req.Header.Set("Authorization", authHeader)
	}
	if cookieHeader != "" {
		req.Header.Set("Cookie", cookieHeader)
	}
	req.Header.Set("Accept", "application/json")

	resp, err := exportClient.Do(req)
	if err != nil {
		return nil, &upstreamError{
			status:    http.StatusBadGateway,
			publicMsg: "Upstream service unavailable",
			err:       fmt.Errorf("executing orders request: %w", err),
		}
	}
	defer func() {
		if closeErr := resp.Body.Close(); closeErr != nil {
			logger.WarnContext(ctx, "failed to close orders response body", "error", closeErr)
		}
	}()

	if resp.StatusCode < http.StatusOK || resp.StatusCode >= http.StatusMultipleChoices {
		return nil, &upstreamError{
			status:    resp.StatusCode,
			publicMsg: "Upstream service returned " + resp.Status,
			err:       fmt.Errorf("unexpected orders status %d", resp.StatusCode),
		}
	}

	body, err := io.ReadAll(io.LimitReader(resp.Body, maxUpstreamBodyBytes+1))
	if err != nil {
		return nil, &upstreamError{
			status:    http.StatusBadGateway,
			publicMsg: "Failed to read upstream response",
			err:       fmt.Errorf("reading orders response: %w", err),
		}
	}
	if len(body) > maxUpstreamBodyBytes {
		return nil, &upstreamError{
			status:    http.StatusBadGateway,
			publicMsg: "Upstream response exceeded size limit",
			err:       errors.New("orders response exceeded max body size"),
		}
	}

	var paged struct {
		Items []orderRecord `json:"items"`
	}
	if err := json.Unmarshal(body, &paged); err == nil && paged.Items != nil {
		return paged.Items, nil
	}

	orders := []orderRecord{}
	if err := json.Unmarshal(body, &orders); err != nil {
		return nil, &upstreamError{
			status:    http.StatusBadGateway,
			publicMsg: "Unexpected upstream payload",
			err:       fmt.Errorf("decoding orders payload: %w", err),
		}
	}
	return orders, nil
}

func formatOrderCSVRow(o orderRecord) []string {
	return []string{
		sanitizeCSVCell(o.ID),
		sanitizeCSVCell(o.Date),
		sanitizeCSVCell(o.Status),
		strconv.FormatFloat(o.Total, 'f', 2, 64),
	}
}

func writeOrdersCSV(ctx context.Context, w http.ResponseWriter, orders []orderRecord) {
	w.Header().Set("Content-Type", "text/csv; charset=utf-8")
	w.Header().Set("Content-Disposition", `attachment; filename="orders.csv"`)
	w.Header().Set("Cache-Control", "no-store")
	w.Header().Set("X-Content-Type-Options", "nosniff")

	cw := csv.NewWriter(w)
	if err := cw.Write([]string{"id", "date", "status", "total"}); err != nil {
		logger.ErrorContext(ctx, "failed to write orders csv header", "error", err)
		return
	}

	flusher, canFlush := w.(http.Flusher)
	for i, o := range orders {
		if err := cw.Write(formatOrderCSVRow(o)); err != nil {
			logger.ErrorContext(ctx, "failed to write orders csv row", "error", err)
			return
		}
		if canFlush && (i+1)%csvFlushBatchSize == 0 {
			cw.Flush()
			if err := cw.Error(); err != nil {
				logger.ErrorContext(ctx, "failed to flush orders csv batch", "error", err)
				return
			}
			flusher.Flush()
		}
	}

	cw.Flush()
	if err := cw.Error(); err != nil {
		logger.ErrorContext(ctx, "failed to flush orders csv", "error", err)
	}
}

// GET streams orders from the Ordering service as a downloadable CSV file.
func GET(w http.ResponseWriter, r *http.Request) {
	ctx := r.Context()
	authHeader := r.Header.Get("Authorization")
	cookieHeader := r.Header.Get("Cookie")
	if authHeader == "" && cookieHeader == "" {
		writeJSONError(ctx, w, http.StatusUnauthorized, "Authentication required")
		return
	}

	gatewayURL := resolveGatewayURL()
	if gatewayURL == "" {
		writeJSONError(ctx, w, http.StatusServiceUnavailable, "Gateway URL not configured")
		return
	}

	targetURL, err := buildOrdersTargetURL(gatewayURL, r.URL.Query())
	if err != nil {
		logger.ErrorContext(ctx, "failed to build orders target url", "error", err)
		writeJSONError(ctx, w, http.StatusInternalServerError, "Invalid gateway URL")
		return
	}

	orders, err := fetchOrders(
		ctx,
		targetURL,
		authHeader,
		cookieHeader,
	)
	if err != nil {
		logger.ErrorContext(ctx, "orders export failed", "error", err)
		var upErr *upstreamError
		if errors.As(err, &upErr) {
			writeJSONError(ctx, w, upErr.status, upErr.publicMsg)
			return
		}
		writeJSONError(ctx, w, http.StatusBadGateway, "Upstream service unavailable")
		return
	}

	writeOrdersCSV(ctx, w, orders)
}
