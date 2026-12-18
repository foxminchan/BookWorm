package proxy

import (
	"net/http"
	"os"
	"strings"

	"github.com/foxminchan/BookWorm/clients/internal/request"
	"nextjs.org/go/proxy"
)

const (
	backofficeCookiePrefix = "backoffice-auth"
	backofficeBasePath     = "/backoffice"
)

// Config limits proxy execution to non-API, non-static routes.
var Config = proxy.Config{
	Matcher: []proxy.Matcher{
		{
			Source: "/((?!api|_next/static|_next/image|favicon.ico|.*\\..*|mockServiceWorker\\.js).*)",
		},
	},
}

func matchesRoute(path, route string) bool {
	prefixedRoute := backofficeBasePath + route
	matchesBare := path == route || strings.HasPrefix(path, route+"/")
	matchesPrefixed := path == prefixedRoute || strings.HasPrefix(path, prefixedRoute+"/")
	return matchesBare || matchesPrefixed
}

func isDevAuthBypass() bool {
	isDev := os.Getenv("NODE_ENV") == "development"
	hasGateway := os.Getenv("NEXT_PUBLIC_GATEWAY_HTTPS") != "" || os.Getenv("NEXT_PUBLIC_GATEWAY_HTTP") != ""
	return isDev && !hasGateway
}

// Proxy guards backoffice routes using the session cookie and redirects
// authenticated users away from the login page.
func Proxy(w http.ResponseWriter, r *http.Request) {
	if isDevAuthBypass() {
		proxy.Next(w)
		return
	}

	path := r.URL.Path
	hasSession := request.HasSessionCookie(r, backofficeCookiePrefix)

	isLoginRoute := matchesRoute(path, "/login")
	isUnauthorizedRoute := matchesRoute(path, "/unauthorized")
	isProtectedRoute := !isLoginRoute && !isUnauthorizedRoute

	if isLoginRoute && hasSession {
		http.Redirect(
			w,
			r,
			request.PublicOrigin(r)+backofficeBasePath,
			http.StatusTemporaryRedirect,
		)
		return
	}

	if isProtectedRoute && !hasSession {
		http.Redirect(
			w,
			r,
			request.PublicOrigin(r)+backofficeBasePath+"/login",
			http.StatusTemporaryRedirect,
		)
		return
	}

	proxy.Next(w)
}
