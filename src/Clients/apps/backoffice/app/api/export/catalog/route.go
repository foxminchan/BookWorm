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

func buildCatalogTargetURL(gatewayURL string, srcQuery url.Values) (string, error) {
	target, err := url.Parse(gatewayURL + "/catalog/api/v1/books")
	if err != nil {
		return "", err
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

func fetchCatalogBooks(r *http.Request, targetURL, authHeader, cookieHeader string) ([]bookRecord, int, string) {
	req, err := http.NewRequestWithContext(r.Context(), http.MethodGet, targetURL, nil)
	if err != nil {
		return nil, http.StatusInternalServerError, "Failed to build upstream request"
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
		return nil, http.StatusBadGateway, fmt.Sprintf("Upstream request failed: %v", err)
	}
	defer resp.Body.Close()

	if resp.StatusCode < 200 || resp.StatusCode >= 300 {
		return nil, resp.StatusCode, "Upstream service returned " + resp.Status
	}

	body, err := io.ReadAll(io.LimitReader(resp.Body, 16<<20))
	if err != nil {
		return nil, http.StatusBadGateway, "Failed to read upstream response"
	}

	var paged struct {
		Items []bookRecord `json:"items"`
	}
	books := []bookRecord{}
	if err := json.Unmarshal(body, &paged); err == nil && paged.Items != nil {
		return paged.Items, 0, ""
	}
	if err := json.Unmarshal(body, &books); err != nil {
		return nil, http.StatusBadGateway, "Unexpected upstream payload"
	}
	return books, 0, ""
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

func writeCatalogCSV(w http.ResponseWriter, books []bookRecord) {
	w.Header().Set("Content-Type", "text/csv; charset=utf-8")
	w.Header().Set("Content-Disposition", `attachment; filename="catalog.csv"`)
	w.Header().Set("Cache-Control", "no-store")

	cw := csv.NewWriter(w)
	_ = cw.Write([]string{
		"id", "name", "status", "price", "priceSale",
		"category", "publisher", "authors", "averageRating", "totalReviews",
	})

	flusher, canFlush := w.(http.Flusher)
	for i, b := range books {
		_ = cw.Write(formatBookCSVRow(b))
		if canFlush && (i+1)%50 == 0 {
			cw.Flush()
			flusher.Flush()
		}
	}
	cw.Flush()
}

// GET streams books from the Catalog service as a downloadable CSV file.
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

	targetURL, err := buildCatalogTargetURL(gatewayURL, r.URL.Query())
	if err != nil {
		writeJSONError(w, http.StatusInternalServerError, "Invalid gateway URL")
		return
	}

	books, errStatus, errMsg := fetchCatalogBooks(r, targetURL, authHeader, cookieHeader)
	if errStatus != 0 {
		writeJSONError(w, errStatus, errMsg)
		return
	}

	writeCatalogCSV(w, books)
}
