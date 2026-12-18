package proxy

import (
	"net/http"
	"slices"
	"strings"

	"github.com/foxminchan/BookWorm/clients/internal/request"
	"nextjs.org/go/proxy"
)

const sessionCookiePrefix = "better-auth"

var authRoutes = []string{"/login", "/register"}

// Config limits proxy execution to non-API, non-static routes.
var Config = proxy.Config{
	Matcher: []proxy.Matcher{
		{
			/*
			 * Match all request paths except for the ones starting with:
			 * - api (API routes)
			 * - _next/static (static files)
			 * - _next/image (image optimization files)
			 * - favicon.ico (favicon file)
			 */
			Source: "/((?!api|_next/static|_next/image|favicon.ico|.*\\..*|mockServiceWorker\\.js).*)",
		},
	},
}

// Proxy redirects authenticated users away from auth routes to the storefront root.
func Proxy(w http.ResponseWriter, r *http.Request) {
	path := r.URL.Path
	isAuthRoute := slices.ContainsFunc(authRoutes, func(route string) bool {
		return strings.HasPrefix(path, route)
	})

	if isAuthRoute && request.HasSessionCookie(r, sessionCookiePrefix) {
		http.Redirect(
			w,
			r,
			request.PublicOrigin(r)+"/",
			http.StatusTemporaryRedirect,
		)
		return
	}

	proxy.Next(w)
}
