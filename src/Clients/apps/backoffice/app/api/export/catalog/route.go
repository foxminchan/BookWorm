package route

import (
	"encoding/json"
	"net/http"
	"net/url"
	"strconv"
	"strings"

	"github.com/foxminchan/BookWorm/clients/internal/export"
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

type listBooksQueryBody struct {
	PageIndex    *int     `json:"pageIndex,omitempty"`
	PageSize     int      `json:"pageSize"`
	OrderBy      string   `json:"orderBy,omitempty"`
	IsDescending *bool    `json:"isDescending,omitempty"`
	Search       string   `json:"search,omitempty"`
	MinPrice     *float64 `json:"minPrice,omitempty"`
	MaxPrice     *float64 `json:"maxPrice,omitempty"`
	CategoryID   []string `json:"categoryId,omitempty"`
	PublisherID  []string `json:"publisherId,omitempty"`
	AuthorIDs    []string `json:"authorIds,omitempty"`
}

func buildCatalogQueryBody(q url.Values) ([]byte, error) {
	body := listBooksQueryBody{
		PageSize:    100,
		OrderBy:     q.Get("orderBy"),
		Search:      q.Get("search"),
		CategoryID:  q["categoryId"],
		PublisherID: q["publisherId"],
		AuthorIDs:   q["authorIds"],
	}

	if raw := q.Get("pageIndex"); raw != "" {
		v, err := strconv.Atoi(raw)
		if err != nil {
			return nil, err
		}
		body.PageIndex = &v
	}
	if raw := q.Get("pageSize"); raw != "" {
		v, err := strconv.Atoi(raw)
		if err != nil {
			return nil, err
		}
		body.PageSize = v
	}
	if raw := q.Get("isDescending"); raw != "" {
		v, err := strconv.ParseBool(raw)
		if err != nil {
			return nil, err
		}
		body.IsDescending = &v
	}
	if raw := q.Get("minPrice"); raw != "" {
		v, err := strconv.ParseFloat(raw, 64)
		if err != nil {
			return nil, err
		}
		body.MinPrice = &v
	}
	if raw := q.Get("maxPrice"); raw != "" {
		v, err := strconv.ParseFloat(raw, 64)
		if err != nil {
			return nil, err
		}
		body.MaxPrice = &v
	}

	return json.Marshal(body)
}

var catalogExportConfig = export.Config[bookRecord]{
	ResourceName: "catalog",
	UpstreamPath: "/catalog/api/v1/books",
	Method:       "QUERY",
	AllowedQueryKeys: []string{
		"pageIndex", "pageSize", "orderBy", "isDescending",
		"search", "minPrice", "maxPrice", "categoryId", "publisherId", "authorIds",
	},
	BuildBody: buildCatalogQueryBody,
	Filename:  "catalog.csv",
	CSVHeaders: []string{
		"id", "name", "status", "price", "priceSale",
		"category", "publisher", "authors", "averageRating", "totalReviews",
	},
	FormatRow: formatBookCSVRow,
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
		export.SanitizeCSVCell(b.ID),
		export.SanitizeCSVCell(b.Name),
		export.SanitizeCSVCell(b.Status),
		strconv.FormatFloat(b.Price, 'f', 2, 64),
		priceSale,
		export.SanitizeCSVCell(category),
		export.SanitizeCSVCell(publisher),
		export.SanitizeCSVCell(strings.Join(authorNames, "; ")),
		strconv.FormatFloat(b.AverageRating, 'f', 2, 64),
		strconv.Itoa(b.TotalReviews),
	}
}

// GET streams books from the Catalog service as a downloadable CSV file.
func GET(w http.ResponseWriter, r *http.Request) {
	export.StreamCSV(w, r, catalogExportConfig)
}
