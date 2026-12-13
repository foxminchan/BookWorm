package route

import (
	"encoding/csv"
	"encoding/json"
	"fmt"
	"io"
	"net/http"
	"net/url"
	"os"
	"strconv"
	"strings"
	"time"
)

type orderRecord struct {
	ID     string  `json:"id"`
	Date   string  `json:"date"`
	Total  float64 `json:"total"`
	Status string  `json:"status"`
}

var exportClient = &http.Client{
	Timeout: 30 * time.Second,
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

// sanitizeCSVCell prevents spreadsheet formula injection when opened in Excel/Sheets.
func sanitizeCSVCell(value string) string {
	if value == "" {
		return ""
	}
	switch value[0] {
	case '=', '+', '-', '@', '\t', '\r':
		return "'" + value
	default:
		return value
	}
}

func writeJSONError(w http.ResponseWriter, status int, message string) {
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(status)
	_ = json.NewEncoder(w).Encode(map[string]string{"error": message})
}

// GET streams orders from the Ordering service as a downloadable CSV file.
func GET(w http.ResponseWriter, r *http.Request) {
	authHeader := r.Header.Get("Authorization")
	cookieHeader := r.Header.Get("Cookie")
	if authHeader == "" && cookieHeader == "" {
		writeJSONError(w, http.StatusUnauthorized, "Authentication required")
		return
	}

	gatewayURL := resolveGatewayURL()
	if gatewayURL == "" {
		writeJSONError(w, http.StatusServiceUnavailable, "Gateway URL not configured")
		return
	}

	target, err := url.Parse(gatewayURL + "/ordering/api/v1/orders")
	if err != nil {
		writeJSONError(w, http.StatusInternalServerError, "Invalid gateway URL")
		return
	}

	srcQuery := r.URL.Query()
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

	req, err := http.NewRequestWithContext(r.Context(), http.MethodGet, target.String(), nil)
	if err != nil {
		writeJSONError(w, http.StatusInternalServerError, "Failed to build upstream request")
		return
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
		writeJSONError(w, http.StatusBadGateway, fmt.Sprintf("Upstream request failed: %v", err))
		return
	}
	defer resp.Body.Close()

	if resp.StatusCode < 200 || resp.StatusCode >= 300 {
		writeJSONError(w, resp.StatusCode, "Upstream service returned "+resp.Status)
		return
	}

	body, err := io.ReadAll(io.LimitReader(resp.Body, 16<<20))
	if err != nil {
		writeJSONError(w, http.StatusBadGateway, "Failed to read upstream response")
		return
	}

	var orders []orderRecord
	if err := json.Unmarshal(body, &orders); err != nil {
		var paged struct {
			Items []orderRecord `json:"items"`
		}
		if err2 := json.Unmarshal(body, &paged); err2 != nil {
			writeJSONError(w, http.StatusBadGateway, "Unexpected upstream payload")
			return
		}
		orders = paged.Items
	}

	w.Header().Set("Content-Type", "text/csv; charset=utf-8")
	w.Header().Set("Content-Disposition", `attachment; filename="orders.csv"`)
	w.Header().Set("Cache-Control", "no-store")

	cw := csv.NewWriter(w)
	_ = cw.Write([]string{"id", "date", "status", "total"})

	flusher, canFlush := w.(http.Flusher)
	for i, o := range orders {
		_ = cw.Write([]string{
			sanitizeCSVCell(o.ID),
			sanitizeCSVCell(o.Date),
			sanitizeCSVCell(o.Status),
			strconv.FormatFloat(o.Total, 'f', 2, 64),
		})
		if canFlush && (i+1)%50 == 0 {
			cw.Flush()
			flusher.Flush()
		}
	}
	cw.Flush()
}
