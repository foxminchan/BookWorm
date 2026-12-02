export type ReportSectionId = "overview" | "frontend" | "backend";
export type ReportSuiteKind = "allure" | "tunit";

export type ReportSubTab = {
	id: string;
	label: string;
	href: string;
	matches: string[];
};

export type ReportSection = {
	id: ReportSectionId;
	label: string;
	href: string;
	matches: string[];
	subTabs?: ReportSubTab[];
};

export type AllureReportSuite = {
	id: string;
	section: ReportSectionId;
	kind: ReportSuiteKind;
	name: string;
	category: string;
	badge: string;
	description: string;
	reportUrl: string;
	coverageUrl?: string;
	workflow: string;
	artifact: string;
	environments: string[];
};

export const DEFAULT_REPORT_SUITE_ID = "unified";

export const REPORT_SECTIONS: ReportSection[] = [
	{
		id: "overview",
		label: "Overview Report",
		href: "/custom/reports",
		matches: ["/custom/reports", "/custom/reports/unified", "/custom/reports/overview"],
	},
	{
		id: "frontend",
		label: "Frontend Report",
		href: "/custom/reports/frontend",
		matches: [
			"/custom/reports/frontend",
			"/custom/reports/storefront",
			"/custom/reports/commerce",
			"/custom/reports/backoffice",
		],
		subTabs: [
			{
				id: "storefront",
				label: "Storefront",
				href: "/custom/reports/storefront",
				matches: ["/custom/reports/frontend", "/custom/reports/storefront"],
			},
			{
				id: "commerce",
				label: "Commerce",
				href: "/custom/reports/commerce",
				matches: ["/custom/reports/commerce"],
			},
			{
				id: "backoffice",
				label: "Backoffice",
				href: "/custom/reports/backoffice",
				matches: ["/custom/reports/backoffice"],
			},
		],
	},
	{
		id: "backend",
		label: "Backend Report",
		href: "/custom/reports/backend",
		matches: ["/custom/reports/backend", "/custom/reports/tunit"],
		subTabs: [
			{
				id: "backend",
				label: "Allure",
				href: "/custom/reports/backend",
				matches: ["/custom/reports/backend"],
			},
			{
				id: "tunit",
				label: "TUnit",
				href: "/custom/reports/tunit",
				matches: ["/custom/reports/tunit"],
			},
		],
	},
];

export const REPORT_SUITES: AllureReportSuite[] = [
	{
		id: "unified",
		section: "overview",
		kind: "allure",
		name: "Overview Report",
		category: "All Suites",
		badge: "BE + FE",
		description:
			"Combined Allure report merging all Backend (Unit, Architecture, Contract & Integration) and Frontend (Storefront, Commerce, Backoffice) test results.",
		reportUrl: "/reports/index.html",
		workflow: "docs.yml",
		artifact: "Merged via allure generate",
		environments: [
			"Backend Unit",
			"Backend Architecture",
			"Backend Contract & Integration",
			"Storefront (FE)",
			"Commerce (FE)",
			"Backoffice (FE)",
		],
	},
	{
		id: "storefront",
		section: "frontend",
		kind: "allure",
		name: "Frontend Report — Storefront",
		category: "Frontend",
		badge: "FE",
		description:
			"Domain feature integration, UI component, hook/atom, property-based fuzz, and E2E test execution report for the Storefront web app.",
		reportUrl: "/reports/storefront/index.html",
		coverageUrl: "/reports/coverage/storefront/index.html",
		workflow: "frontend-ci.yml",
		artifact: "allure-report-storefront",
		environments: [
			"Domain Features",
			"UI Components",
			"Hooks, Atoms & Utilities",
			"Property & Fuzz Tests",
			"E2E (Playwright BDD)",
		],
	},
	{
		id: "commerce",
		section: "frontend",
		kind: "allure",
		name: "Frontend Report — Commerce",
		category: "Frontend",
		badge: "FE",
		description:
			"Domain feature integration, UI component, and hook/utility test execution report for the Commerce microfrontend app.",
		reportUrl: "/reports/commerce/index.html",
		coverageUrl: "/reports/coverage/commerce/index.html",
		workflow: "frontend-ci.yml",
		artifact: "allure-report-commerce",
		environments: ["Domain Features", "UI Components", "Hooks & Utilities"],
	},
	{
		id: "backoffice",
		section: "frontend",
		kind: "allure",
		name: "Frontend Report — Backoffice",
		category: "Frontend",
		badge: "FE",
		description:
			"Domain feature integration, UI component, hook/core utility, and E2E test execution report for the Backoffice administrative portal.",
		reportUrl: "/reports/backoffice/index.html",
		coverageUrl: "/reports/coverage/backoffice/index.html",
		workflow: "frontend-ci.yml",
		artifact: "allure-report-backoffice",
		environments: [
			"Domain Features",
			"UI Components",
			"Hooks & Core Utilities",
			"E2E (Playwright BDD)",
		],
	},
	{
		id: "backend",
		section: "backend",
		kind: "allure",
		name: "Backend Report — Allure",
		category: "Backend",
		badge: "BE",
		description:
			"Unit, architecture fitness, integration, and contract test execution report for BookWorm .NET services.",
		reportUrl: "/reports/backend/index.html",
		coverageUrl: "/reports/coverage/backend/index.html",
		workflow: "sonar.yml",
		artifact: "allure-report-backend",
		environments: [
			"Microservice Unit Tests",
			"Architecture Fitness Tests",
			"Contract & Integration Tests",
		],
	},
	{
		id: "tunit",
		section: "backend",
		kind: "tunit",
		name: "Backend Report — TUnit",
		category: "Backend",
		badge: "BE",
		description:
			"Per-project self-contained TUnit HTML test reports generated for BookWorm backend test projects in CI.",
		reportUrl: "/reports/tunit/manifest.json",
		workflow: "sonar.yml",
		artifact: "tunit-report-backend",
		environments: ["Microservice Unit Tests", "Architecture Fitness Tests", "Contract Tests"],
	},
];

export const REPORT_SUITE_ALIASES: Record<string, string> = {
	overview: "unified",
	frontend: "storefront",
};
