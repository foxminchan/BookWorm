// Package request provides shared session-cookie and public-origin helpers
// for Next.js proxy.go handlers across BookWorm frontend applications.
package request

import (
	"cmp"
	"net"
	"net/http"
	"net/url"
	"os"
	"slices"
	"strings"
	"unicode"
)

const defaultSessionCookieName = "session_token"

var (
	cookieSeparators = [2]string{".", "-"}
	gatewayEnvKeys   = [2]string{"NEXT_PUBLIC_GATEWAY_HTTPS", "NEXT_PUBLIC_GATEWAY_HTTP"}
)

// HasSessionCookie reports whether r carries a non-empty Better Auth session
// cookie for cookiePrefix, checking `__Secure-`-prefixed and unprefixed
// `<prefix>.session_token` cookies before `<prefix>-session_token`.
func HasSessionCookie(r *http.Request, cookiePrefix string) bool {
	for _, sep := range cookieSeparators {
		base := cookiePrefix + sep + defaultSessionCookieName
		if cookiePairValue(r, base) != "" {
			return true
		}
	}
	return false
}

// ResolveGatewayURL returns the configured YARP gateway base URL without a trailing slash.
func ResolveGatewayURL() string {
	raw := cmp.Or(
		strings.TrimSpace(os.Getenv("NEXT_PUBLIC_GATEWAY_HTTPS")),
		strings.TrimSpace(os.Getenv("NEXT_PUBLIC_GATEWAY_HTTP")),
	)
	return strings.TrimRight(raw, "/")
}

// MatchesRoutePrefix reports whether path matches any route in routes at a segment boundary.
func MatchesRoutePrefix(path string, routes []string) bool {
	return slices.ContainsFunc(routes, func(route string) bool {
		return path == route || strings.HasPrefix(path, route+"/")
	})
}

// PublicOrigin returns the external browser origin for r, honoring validated
// reverse-proxy headers (`X-Forwarded-Proto`, `X-Forwarded-Host`, `Host`) so
// internal HTTP hops never downgrade redirect Location headers to `http://`,
// while preventing open-redirect Host header injection.
func PublicOrigin(r *http.Request) string {
	forwardedProto := validForwardedProto(r.Header.Get("X-Forwarded-Proto"))
	forwardedHost := firstHeaderValue(forwardedHostHeader(r))

	fallbackOrigin, reqHost := requestOrigin(r)
	if appURL := parseOriginURL(os.Getenv("NEXT_PUBLIC_APP_URL")); appURL != nil {
		fallbackOrigin = appURL.Scheme + "://" + normalizeHost(appURL.Scheme, appURL.Host)
	}

	if forwardedProto == "" || forwardedHost == "" {
		return fallbackOrigin
	}
	if !isValidHostHeader(forwardedProto, forwardedHost) {
		return fallbackOrigin
	}
	normalizedHost := normalizeHost(forwardedProto, forwardedHost)
	if !isAllowedHost(normalizedHost, reqHost) {
		return fallbackOrigin
	}

	return forwardedProto + "://" + normalizedHost
}

func cookiePairValue(r *http.Request, name string) string {
	if cookie, err := r.Cookie("__Secure-" + name); err == nil {
		return cookie.Value
	}
	if cookie, err := r.Cookie(name); err == nil {
		return cookie.Value
	}
	return ""
}

func validForwardedProto(raw string) string {
	proto := strings.ToLower(firstHeaderValue(raw))
	if proto == "http" || proto == "https" {
		return proto
	}
	return ""
}

func forwardedHostHeader(r *http.Request) string {
	if values := r.Header.Values("X-Forwarded-Host"); len(values) > 0 {
		return values[0]
	}
	return cmp.Or(r.Header.Get("Host"), r.Host)
}

func firstHeaderValue(raw string) string {
	first, _, _ := strings.Cut(raw, ",")
	return strings.TrimSpace(first)
}

func parseOriginURL(raw string) *url.URL {
	if raw == "" {
		return nil
	}
	parsed, err := url.Parse(raw)
	if err != nil || parsed.Host == "" {
		return nil
	}
	if parsed.Scheme != "http" && parsed.Scheme != "https" {
		return nil
	}
	return parsed
}

func normalizeHost(scheme, host string) string {
	hostname, port, err := net.SplitHostPort(host)
	if err != nil {
		return host
	}
	isDefaultPort := (scheme == "http" && port == "80") || (scheme == "https" && port == "443")
	if !isDefaultPort {
		return host
	}
	if strings.Contains(hostname, ":") {
		return "[" + hostname + "]"
	}
	return hostname
}

func isValidHostHeader(proto, host string) bool {
	hasInvalidChars := strings.ContainsFunc(host, unicode.IsSpace) || strings.ContainsAny(host, "/\\?#@")
	if host == "" || hasInvalidChars {
		return false
	}

	parsed, err := url.Parse(proto + "://" + host)
	if err != nil {
		return false
	}

	matchesHost := strings.EqualFold(normalizeHost(proto, parsed.Host), normalizeHost(proto, host))
	hasNoPathOrQuery := parsed.Path == "" && parsed.RawPath == "" && parsed.RawQuery == ""
	hasNoUserOrFragment := parsed.User == nil && parsed.Fragment == ""
	return matchesHost && hasNoPathOrQuery && hasNoUserOrFragment
}

func isAllowedHost(candidate, reqHost string) bool {
	appURL := parseOriginURL(os.Getenv("NEXT_PUBLIC_APP_URL"))
	mustEnforce := appURL != nil || os.Getenv("NODE_ENV") == "production"
	if !mustEnforce {
		return true
	}
	if strings.EqualFold(candidate, reqHost) {
		return true
	}
	if appURL != nil && strings.EqualFold(candidate, normalizeHost(appURL.Scheme, appURL.Host)) {
		return true
	}
	for _, envKey := range gatewayEnvKeys {
		if parsed := parseOriginURL(os.Getenv(envKey)); parsed != nil {
			if strings.EqualFold(candidate, normalizeHost(parsed.Scheme, parsed.Host)) {
				return true
			}
		}
	}
	return false
}

func requestOrigin(r *http.Request) (string, string) {
	scheme := "http"
	switch {
	case r.URL != nil && (r.URL.Scheme == "http" || r.URL.Scheme == "https"):
		scheme = r.URL.Scheme
	case r.TLS != nil:
		scheme = "https"
	}

	host := cmp.Or(r.Host, r.Header.Get("Host"))
	if host == "" && r.URL != nil {
		host = r.URL.Host
	}
	host = normalizeHost(scheme, host)
	return scheme + "://" + host, host
}
