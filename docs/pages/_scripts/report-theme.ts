export type ReportTheme = "light" | "dark";

export function getCatalogTheme(): ReportTheme {
	const attr = document.documentElement.getAttribute("data-theme");
	if (attr === "light" || attr === "dark") return attr;
	return window.matchMedia?.("(prefers-color-scheme: dark)").matches ? "dark" : "light";
}

export function persistTheme(storageKey: string, theme: ReportTheme): boolean {
	try {
		localStorage.setItem(storageKey, theme);
		return true;
	} catch {
		return false;
	}
}

export function getSameOriginFrameContext(frame: HTMLIFrameElement): {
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

export function observeCatalogTheme(frame: HTMLIFrameElement, onThemeChange: () => void) {
	const observer = new MutationObserver(() => {
		if (!frame.isConnected) {
			observer.disconnect();
			return;
		}
		onThemeChange();
	});

	observer.observe(document.documentElement, {
		attributes: true,
		attributeFilter: ["data-theme"],
	});
}
