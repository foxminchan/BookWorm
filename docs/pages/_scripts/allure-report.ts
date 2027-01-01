function showFallback(loading: HTMLElement | null, fallback: HTMLElement | null) {
	loading?.classList.add("hidden");
	if (fallback) {
		fallback.classList.remove("hidden");
		fallback.classList.add("flex");
	}
}

function normalizeReportPath(pathname: string) {
	return pathname.replace(/\/index\.html$/i, "").replace(/\/+$/, "");
}

function getCatalogTheme(): "light" | "dark" {
	const attr = document.documentElement.getAttribute("data-theme");
	if (attr === "light" || attr === "dark") return attr;
	return window.matchMedia?.("(prefers-color-scheme: dark)").matches ? "dark" : "light";
}

function persistTheme(theme: "light" | "dark"): boolean {
	try {
		// Allure 3 reads localStorage["theme"] ("light" | "dark" | "auto") on startup
		localStorage.setItem("theme", theme);
		return true;
	} catch {
		return false;
	}
}

function getSameOriginFrameContext(frame: HTMLIFrameElement): {
	win: Window;
	doc: Document;
} | null {
	try {
		const win = frame.contentWindow;
		const doc = frame.contentDocument;
		if (!win || !doc) return null;
		// Access location.href to verify same-origin before returning
		void win.location.href;
		return { win, doc };
	} catch {
		return null;
	}
}

function resolveSameOriginUrl(rawUrl: string, baseUri: string): URL | null {
	try {
		const resolved = new URL(rawUrl, baseUri);
		return resolved.origin === window.location.origin ? resolved : null;
	} catch {
		return null;
	}
}

function syncAllureTheme(frame: HTMLIFrameElement, theme = getCatalogTheme()) {
	persistTheme(theme);

	const context = getSameOriginFrameContext(frame);
	context?.doc.documentElement?.setAttribute("data-theme", theme);
}

function observeCatalogTheme(frame: HTMLIFrameElement) {
	const observer = new MutationObserver(() => {
		if (!frame.isConnected) {
			observer.disconnect();
			return;
		}
		syncAllureTheme(frame);
	});

	observer.observe(document.documentElement, {
		attributes: true,
		attributeFilter: ["data-theme"],
	});
}

function keepNavigationInsideIframe(
	frame: HTMLIFrameElement,
	initialReportUrl: string,
	backButton: HTMLButtonElement | null,
	standaloneLink: HTMLAnchorElement | null
) {
	const initialPath = normalizeReportPath(
		new URL(initialReportUrl, window.location.origin).pathname
	);

	frame.addEventListener("load", () => {
		syncAllureTheme(frame);

		const context = getSameOriginFrameContext(frame);
		if (!context) return;

		const { win, doc } = context;
		const currentUrl = new URL(win.location.href);
		const isAtSummary = normalizeReportPath(currentUrl.pathname) === initialPath;

		if (backButton) {
			backButton.classList.toggle("hidden", isAtSummary);
			backButton.classList.toggle("inline-flex", !isAtSummary);
		}
		if (standaloneLink) {
			standaloneLink.href = currentUrl.href;
		}

		doc.addEventListener(
			"click",
			(event) => {
				if (
					event.defaultPrevented ||
					event.button !== 0 ||
					event.metaKey ||
					event.ctrlKey ||
					event.shiftKey ||
					event.altKey
				) {
					return;
				}

				const anchor = (event.target as Element | null)?.closest?.(
					"a[href]"
				) as HTMLAnchorElement | null;
				if (!anchor || anchor.target !== "_blank") return;

				if (resolveSameOriginUrl(anchor.href, doc.baseURI)) {
					anchor.target = "_self";
				}
			},
			true
		);

		const originalOpen = win.open.bind(win);
		win.open = (targetUrl?: string | URL, target?: string, features?: string) => {
			if (targetUrl) {
				const resolvedUrl = resolveSameOriginUrl(targetUrl.toString(), doc.baseURI);
				if (resolvedUrl) {
					win.location.assign(resolvedUrl.href);
					return win;
				}
			}
			return originalOpen(targetUrl, target, features);
		};
	});

	backButton?.addEventListener("click", () => {
		frame.src = initialReportUrl;
	});
}

export function initAllureReport() {
	const frame = document.getElementById("allure-frame") as HTMLIFrameElement | null;
	const fallback = document.getElementById("allure-fallback");
	const loading = document.getElementById("allure-loading");
	const backButton = document.getElementById("allure-back-summary") as HTMLButtonElement | null;
	const standaloneLink = document.getElementById(
		"allure-standalone-link"
	) as HTMLAnchorElement | null;
	const url = frame?.dataset.reportUrl;

	if (!frame || !fallback || !url || frame.dataset.initialized === "true") return;
	frame.dataset.initialized = "true";

	keepNavigationInsideIframe(frame, url, backButton, standaloneLink);
	observeCatalogTheme(frame);
	syncAllureTheme(frame);

	fetch(url)
		.then(async (res) => {
			if (!frame.isConnected) return;
			if (!res.ok) {
				showFallback(loading, fallback);
				return;
			}
			const html = await res.text();
			if (!frame.isConnected) return;
			if (html.includes("404: Not found") || html.includes("data-not-found")) {
				showFallback(loading, fallback);
				return;
			}
			syncAllureTheme(frame);
			frame.src = url;
			frame.classList.remove("hidden");
			loading?.classList.add("hidden");
			fallback.classList.add("hidden");
		})
		.catch(() => {
			if (!frame.isConnected) return;
			showFallback(loading, fallback);
		});
}

document.addEventListener("astro:page-load", initAllureReport);
if (document.readyState !== "loading") {
	initAllureReport();
}
