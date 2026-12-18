package proxy

import (
	"net/http"
	"net/url"
	"slices"
	"strings"

	"github.com/foxminchan/BookWorm/clients/internal/request"
	"nextjs.org/go/proxy"
)

const sessionCookiePrefix = "better-auth"

var protectedRoutes = []string{"/basket", "/checkout", "/account"}

// Config limits proxy execution to non-API, non-static routes.
var Config = proxy.Config{
	Matcher: []proxy.Matcher{
		{
			/*
			 * Match all request paths except for the ones starting with:
			 * - api (API routes, including /api/health)
			 * - commerce-assets (microfrontend static/image assets)
			 * - _next/static (static files)
			 * - _next/image (image optimization files)
			 * - favicon.ico (favicon file)
			 */
			Source: "/((?!api|commerce-assets|_next/static|_next/image|favicon.ico|.*\\..*|mockServiceWorker\\.js).*)",
		},
	},
}

// Proxy redirects unauthenticated requests on protected commerce routes to
// /login with a callbackUrl query parameter.
func Proxy(w http.ResponseWriter, r *http.Request) {
	path := r.URL.Path
	isProtected := slices.ContainsFunc(protectedRoutes, func(route string) bool {
		return strings.HasPrefix(path, route)
	})

	if isProtected && !request.HasSessionCookie(r, sessionCookiePrefix) {
		query := url.Values{}
		query.Set("callbackUrl", path)
		http.Redirect(
			w,
			r,
			request.PublicOrigin(r)+"/login?"+query.Encode(),
			http.StatusTemporaryRedirect,
		)
		return
	}

	proxy.Next(w)
}
