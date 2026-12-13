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

type namedEntity struct {
	Name string `json:"name"`
}

type bookRecord struct {
	ID            string        `json:"id"`
	Name          string        `json:"name"`
	Price         float64       `json:"price"`
	PriceSale     *float64      `json:"priceSale"`
	Status        string        `json:"status"`
	Category      *namedEntity  `json:"category"`
	Publisher     *namedEntity  `json:"publisher"`
	Authors       []namedEntity `json:"authors"`
	AverageRating float64       `json:"averageRating"`
	TotalReviews  int           `json:"totalReviews"`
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

func buildCatalogTargetURL(gatewayURL string, srcQuery url.Values) (string, error) {
	target, err := url.Parse(gatewayURL + "/catalog/api/v1/books")
	if err != nil {
		return "", fmt.Errorf("parsing catalog gateway url: %w", err)
	}

	dstQuery := target.Query()
	for _, key := range []string{
		"pageIndex", "pageSize", "orderBy", "isDescending",
		"search", "minPrice", "maxPrice", "categoryId", "publisherId", "authorId",
	} {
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

func fetchCatalogBooks(
	ctx context.Context,
	targetURL string,
	authHeader string,
	cookieHeader string,
) ([]bookRecord, error) {
	req, err := http.NewRequestWithContext(ctx, http.MethodGet, targetURL, nil)
	if err != nil {
		return nil, &upstreamError{
			status:    http.StatusInternalServerError,
			publicMsg: "Failed to build upstream request",
			err:       fmt.Errorf("building catalog request: %w", err),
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
			err:       fmt.Errorf("executing catalog request: %w", err),
		}
	}
	defer func() {
		if closeErr := resp.Body.Close(); closeErr != nil {
			logger.WarnContext(ctx, "failed to close catalog response body", "error", closeErr)
		}
	}()

	if resp.StatusCode < http.StatusOK || resp.StatusCode >= http.StatusMultipleChoices {
		return nil, &upstreamError{
			status:    resp.StatusCode,
			publicMsg: "Upstream service returned " + resp.Status,
			err:       fmt.Errorf("unexpected catalog status %d", resp.StatusCode),
		}
	}

	body, err := io.ReadAll(io.LimitReader(resp.Body, maxUpstreamBodyBytes+1))
	if err != nil {
		return nil, &upstreamError{
			status:    http.StatusBadGateway,
			publicMsg: "Failed to read upstream response",
			err:       fmt.Errorf("reading catalog response: %w", err),
		}
	}
	if len(body) > maxUpstreamBodyBytes {
		return nil, &upstreamError{
			status:    http.StatusBadGateway,
			publicMsg: "Upstream response exceeded size limit",
			err:       errors.New("catalog response exceeded max body size"),
		}
	}

	var paged struct {
		Items []bookRecord `json:"items"`
	}
	if err := json.Unmarshal(body, &paged); err == nil && paged.Items != nil {
		return paged.Items, nil
	}

	books := []bookRecord{}
	if err := json.Unmarshal(body, &books); err != nil {
		return nil, &upstreamError{
			status:    http.StatusBadGateway,
			publicMsg: "Unexpected upstream payload",
			err:       fmt.Errorf("decoding catalog payload: %w", err),
		}
	}
	return books, nil
}

func formatBookCSVRow(b bookRecord) []string {
	priceSale := ""
	if b.PriceSale != nil {
		priceSale = strconv.FormatFloat(*b.PriceSale, 'f', 2, 64)
	}
	category := ""
	if b.Category != nil {
		category = b.Category.Name
	}
	publisher := ""
	if b.Publisher != nil {
		publisher = b.Publisher.Name
	}
	authorNames := make([]string, 0, len(b.Authors))
	for _, a := range b.Authors {
		if a.Name != "" {
			authorNames = append(authorNames, a.Name)
		}
	}

	return []string{
		sanitizeCSVCell(b.ID),
		sanitizeCSVCell(b.Name),
		sanitizeCSVCell(b.Status),
		strconv.FormatFloat(b.Price, 'f', 2, 64),
		priceSale,
		sanitizeCSVCell(category),
		sanitizeCSVCell(publisher),
		sanitizeCSVCell(strings.Join(authorNames, "; ")),
		strconv.FormatFloat(b.AverageRating, 'f', 2, 64),
		strconv.Itoa(b.TotalReviews),
	}
}

func writeCatalogCSV(ctx context.Context, w http.ResponseWriter, books []bookRecord) {
	w.Header().Set("Content-Type", "text/csv; charset=utf-8")
	w.Header().Set("Content-Disposition", `attachment; filename="catalog.csv"`)
	w.Header().Set("Cache-Control", "no-store")
	w.Header().Set("X-Content-Type-Options", "nosniff")

	cw := csv.NewWriter(w)
	if err := cw.Write([]string{
		"id", "name", "status", "price", "priceSale",
		"category", "publisher", "authors", "averageRating", "totalReviews",
	}); err != nil {
		logger.ErrorContext(ctx, "failed to write catalog csv header", "error", err)
		return
	}

	flusher, canFlush := w.(http.Flusher)
	for i, b := range books {
		if err := cw.Write(formatBookCSVRow(b)); err != nil {
			logger.ErrorContext(ctx, "failed to write catalog csv row", "error", err)
			return
		}
		if canFlush && (i+1)%csvFlushBatchSize == 0 {
			cw.Flush()
			if err := cw.Error(); err != nil {
				logger.ErrorContext(ctx, "failed to flush catalog csv batch", "error", err)
				return
			}
			flusher.Flush()
		}
	}

	cw.Flush()
	if err := cw.Error(); err != nil {
		logger.ErrorContext(ctx, "failed to flush catalog csv", "error", err)
	}
}

// GET streams books from the Catalog service as a downloadable CSV file.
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

	targetURL, err := buildCatalogTargetURL(gatewayURL, r.URL.Query())
	if err != nil {
		logger.ErrorContext(ctx, "failed to build catalog target url", "error", err)
		writeJSONError(ctx, w, http.StatusInternalServerError, "Invalid gateway URL")
		return
	}

	books, err := fetchCatalogBooks(
		ctx,
		targetURL,
		authHeader,
		cookieHeader,
	)
	if err != nil {
		logger.ErrorContext(ctx, "catalog export failed", "error", err)
		var upErr *upstreamError
		if errors.As(err, &upErr) {
			writeJSONError(ctx, w, upErr.status, upErr.publicMsg)
			return
		}
		writeJSONError(ctx, w, http.StatusBadGateway, "Upstream service unavailable")
		return
	}

	writeCatalogCSV(ctx, w, books)
}
