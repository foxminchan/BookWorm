package route

import (
	"net/http"
	"strconv"

	"github.com/foxminchan/BookWorm/clients/internal/export"
)

type orderRecord struct {
	ID     string  `json:"id"`
	Date   string  `json:"date"`
	Total  float64 `json:"total"`
	Status string  `json:"status"`
}

var ordersExportConfig = export.Config[orderRecord]{
	ResourceName:     "orders",
	UpstreamPath:     "/ordering/api/v1/orders",
	AllowedQueryKeys: []string{"pageIndex", "pageSize", "status", "buyerId"},
	Filename:         "orders.csv",
	CSVHeaders:       []string{"id", "date", "status", "total"},
	FormatRow:        formatOrderCSVRow,
}

func formatOrderCSVRow(o orderRecord) []string {
	return []string{
		export.SanitizeCSVCell(o.ID),
		export.SanitizeCSVCell(o.Date),
		export.SanitizeCSVCell(o.Status),
		strconv.FormatFloat(o.Total, 'f', 2, 64),
	}
}

// GET streams orders from the Ordering service as a downloadable CSV file.
func GET(w http.ResponseWriter, r *http.Request) {
	export.StreamCSV(w, r, ordersExportConfig)
}
