/** @type {import('@eventcatalog/core/bin/eventcatalog.config').Config} */
export default {
	title: "BookWorm",

	tagline:
		"Living architecture catalog for BookWorm. Explore bounded contexts, services, dependencies, and message contracts across the platform.",

	organizationName: "BookWorm",
	theme: "sapphire",
	colorMode: {
		default: "system",
		allowToggle: true,
	},
	banner: {
		message:
			"Storefront has been decoupled into micro-frontends with a dedicated commerce app and shared shell.",
		link: {
			label: "Read the architecture guide",
			href: "/docs/custom/frontend/006-microfrontend-architecture",
		},
		type: "info",
		dismissible: true,
		id: "microfrontend-architecture-2026",
	},
	homepageLink: "https://foxminchan.github.io/BookWorm/",
	editUrl: "https://github.com/foxminchan/BookWorm/edit/main/docs",
	output: "static",
	trailingSlash: false,
	base: "/BookWorm",

	linkValidation: {
		onBrokenLinks: "error",
		onBrokenAnchors: process.env.CI ? "error" : "warn",
		ignore: ["/BookWorm", "/miro", "/reports/**"],
	},

	search: {
		type: "resource",
	},

	lastUpdated: {
		enabled: true,
	},

	navigation: {
		pages: ["list:top-level-domains", "list:top-level-diagrams", "list:all"],
		header: [
			{
				label: "Architecture",
				href: "/visualiser/system-context-map",
				match: "/visualiser",
			},
			{
				label: "Docs",
				href: "/docs/custom",
				match: "/docs/custom",
			},
			{
				label: "Schemas",
				href: "/schemas/explorer",
				match: "/schemas",
			},
			{
				label: "Resources",
				items: [
					{
						label: "Explore",
						items: [
							{
								label: "Domains",
								href: "/discover/domains",
								icon: "Layers",
								description: "Bounded contexts across BookWorm",
							},
							{
								label: "Services",
								href: "/discover/services",
								icon: "Server",
								description: "Microservices and message contracts",
							},
							{
								label: "Events",
								href: "/discover/events",
								icon: "Zap",
								description: "Domain and integration events",
							},
							{
								label: "Flows",
								href: "/discover/flows",
								icon: "Workflow",
								description: "End-to-end business workflows",
							},
							{
								label: "Proposals",
								href: "/discover/proposals",
								icon: "Lightbulb",
								description: "Architecture change proposals from draft to decision",
							},
							{
								label: "Architecture Graph",
								href: "/visualiser/graph",
								icon: "Network",
								description: "Catalog-wide interactive dependency graph",
							},
						],
					},
					{
						label: "Quality & Organization",
						items: [
							{
								label: "Test Reports",
								href: "/custom/reports",
								icon: "FlaskConical",
								description: "Allure and TUnit test dashboards",
							},
							{
								label: "Code Quality",
								href: "https://sonarcloud.io/summary/overall?id=foxminchan_BookWorm&branch=main",
								icon: "BarChart3",
								description: "SonarCloud analysis and coverage metrics",
							},
							{
								label: "OSSF Scorecard",
								href: "https://scorecard.dev/viewer/?uri=github.com/foxminchan/BookWorm",
								icon: "ShieldCheck",
								description: "OpenSSF security posture and checks",
							},
							{
								label: "Teams",
								href: "/directory/teams",
								icon: "Users",
								description: "Domain and service ownership",
							},
						],
					},
				],
			},
		],
		groups: [
			{ id: "main", items: [{ id: "home" }, { id: "docs" }] },
			{ id: "browse", label: "Browse", items: [{ id: "catalog" }, { id: "schemas" }] },
			{
				id: "quality",
				label: "Quality",
				items: [
					{
						id: "test-reports",
						label: "Test Reports",
						href: "/custom/reports",
						icon: "FlaskConical",
						match: "/custom/reports",
					},
				],
			},
			{ id: "people", label: "Organization", items: [{ id: "teams" }, { id: "users" }] },
			{ id: "settings-group", position: "bottom", items: [{ id: "settings" }] },
		],
	},

	customDocs: {
		sidebar: [
			{
				label: "Product & Business",
				items: [
					{
						label: "Domain Business Rules and Edge Cases",
						slug: "development/016-domain-business-rules-and-edge-cases",
					},
					{
						label: "Feature Placement and Acceptance Checklist",
						slug: "development/017-feature-placement-and-acceptance-checklist",
					},
				],
			},
			{
				label: "Development Guide",
				items: [
					{
						label: "Onboarding & Workflow",
						items: [
							{ label: "Run BookWorm locally", slug: "development/000-local-quickstart" },
							{ label: "Developer Onboarding", slug: "development/001-developer-onboarding" },
							{ label: "Getting Started", slug: "development/002-getting-started" },
							{ label: "Development Workflow", slug: "development/003-development-workflow" },
							{ label: "Pull Request Process", slug: "development/006-pull-request-process" },
							{ label: "Troubleshoot Local Dev", slug: "development/007-troubleshoot-local-dev" },
						],
					},
					{
						label: "Tutorials & Recipes",
						items: [
							{
								label: "Add a Vertical Slice (End-to-End)",
								slug: "development/012-add-vertical-slice",
							},
							{ label: "Add a New Microservice", slug: "development/013-add-microservice" },
							{
								label: "Add an AI Agent or MCP Tool",
								slug: "development/014-add-ai-agent-or-mcp-tool",
							},
							{
								label: "Centralized Avro Contracts Workflow",
								slug: "development/010-centralized-avro-contracts-workflow",
							},
						],
					},
					{
						label: "Testing & Quality",
						items: [
							{ label: "Testing Execution", slug: "development/005-testing" },
							{ label: "Testing Matrix", slug: "development/008-testing-matrix" },
							{
								label: "AI Agent Evaluation & Safety Testing",
								slug: "development/015-ai-agent-evaluation-and-safety-testing",
							},
						],
					},
					{
						label: "Standards & Tooling",
						items: [
							{ label: "Engineering Standards", slug: "development/004-engineering-standards" },
							{ label: "Custom Agents", slug: "development/009-custom-agents" },
							{ label: "Documentation Guide", slug: "development/011-documentation-guide" },
						],
					},
				],
			},
			{
				label: "Platform Reference",
				items: [
					{ label: "Overview", slug: "platform" },
					{
						label: "Azure Platform & Topology Overview",
						slug: "platform/001-platform-overview",
					},
					{
						label: "Container Apps & Compute Inventory",
						slug: "platform/002-compute-and-container-apps",
					},
					{
						label: "Stateful Data, AI & Messaging Infrastructure",
						slug: "platform/003-data-ai-and-messaging-resources",
					},
					{
						label: "Identity, Entra Agent Identities & RBAC Matrix",
						slug: "platform/004-identity-and-rbac-matrix",
					},
					{
						label: "Quartz Scheduler Schema Reference",
						slug: "platform/005-quartz-schema",
					},
					{
						label: "API and Contracts Index",
						slug: "platform/006-api-and-contracts",
					},
				],
			},
			{
				label: "Frontend Reference",
				items: [
					{ label: "Overview", slug: "frontend" },
					{
						label: "Workspace & Dependency Tiers",
						slug: "frontend/001-monorepo-architecture",
					},
					{
						label: "Applications & Zone Routing",
						slug: "frontend/002-applications-and-routing",
					},
					{
						label: "Data Flow & Gateway Integration",
						slug: "frontend/003-data-fetching-and-state",
					},
					{
						label: "Quality Gates & Verification",
						slug: "frontend/004-testing-and-quality-gates",
					},
					{
						label: "Design System & UI Governance",
						slug: "frontend/005-accessibility",
					},
					{
						label: "Multi-Zone Composition",
						slug: "frontend/006-microfrontend-architecture",
					},
					{
						label: "Client State & Feature Slices",
						slug: "frontend/007-architecture-and-state-design",
					},
					{
						label: "Accessibility & Inclusive UX",
						slug: "frontend/008-accessibility-principles",
					},
					{
						label: "Customer Surface Onboarding",
						slug: "frontend/009-add-customer-page",
					},
					{
						label: "Rendering & Caching Strategy",
						slug: "frontend/010-rendering-and-caching-strategy",
					},
					{
						label: "Authentication & Session Boundaries",
						slug: "frontend/011-authentication-and-session-boundaries",
					},
					{
						label: "Performance & Observability",
						slug: "frontend/012-performance-and-observability",
					},
					{
						label: "Go Route Handlers",
						slug: "frontend/013-go-route-handlers",
					},
				],
			},
			{
				label: "Operational Guides",
				autogenerated: { directory: "/operational" },
			},
			{
				label: "Miscellaneous",
				autogenerated: { directory: "/misc" },
			},
			{
				label: "Architecture",
				items: [
					{ label: "Overview", slug: "arc42" },
					{ label: "Architecture Overview", slug: "arc42/00-c4-overview" },
					{
						label: "1. Introduction and Goals",
						slug: "arc42/01-introduction-and-goals",
						items: [
							{
								label: "Introduction",
								slug: "arc42/01-introduction-and-goals/001-introduction",
							},
							{
								label: "Requirements Overview",
								slug: "arc42/01-introduction-and-goals/002-requirements-overview",
							},
							{
								label: "Quality Goals",
								slug: "arc42/01-introduction-and-goals/003-quality-goals",
							},
							{
								label: "Stakeholders",
								slug: "arc42/01-introduction-and-goals/004-stakeholders",
							},
						],
					},
					{
						label: "2. Architecture Constraints",
						slug: "arc42/02-architecture-constraints",
					},
					{
						label: "3. Context and Scope",
						slug: "arc42/03-context-and-scope",
						items: [
							{
								label: "Overview",
								slug: "arc42/03-context-and-scope/001-overview",
							},
							{
								label: "Business Context",
								slug: "arc42/03-context-and-scope/002-business-context",
							},
							{
								label: "Technical Context",
								slug: "arc42/03-context-and-scope/003-technical-context",
							},
						],
					},
					{
						label: "4. Solution Strategy",
						slug: "arc42/04-solution-strategy",
					},
					{
						label: "5. Building Block View",
						slug: "arc42/05-building-block-view",
						items: [
							{
								label: "Whitebox Overall System",
								slug: "arc42/05-building-block-view/001-whitebox-overall-system",
							},
							{
								label: "Level 2",
								slug: "arc42/05-building-block-view/002-level-2",
							},
							{
								label: "Level 3",
								slug: "arc42/05-building-block-view/003-level-3",
							},
						],
					},
					{
						label: "6. Runtime View",
						slug: "arc42/06-runtime-view",
						items: [
							{
								label: "Checkout and Order Coordination",
								slug: "arc42/06-runtime-view/001-checkout-and-order-coordination",
							},
							{
								label: "Catalog Search Index Maintenance",
								slug: "arc42/06-runtime-view/002-catalog-search-index-maintenance",
							},
							{
								label: "Feedback and Rating Projection",
								slug: "arc42/06-runtime-view/003-feedback-and-rating-projection",
							},
							{
								label: "Conversational Book Discovery",
								slug: "arc42/06-runtime-view/004-conversational-book-discovery",
							},
							{
								label: "Notification Delivery and Maintenance",
								slug: "arc42/06-runtime-view/005-notification-delivery-and-maintenance",
							},
						],
					},
					{
						label: "7. Deployment View",
						slug: "arc42/07-deployment-view",
						items: [
							{
								label: "Infrastructure Level 1",
								slug: "arc42/07-deployment-view/001-infrastructure-level-1",
							},
							{
								label: "Infrastructure Level 2",
								slug: "arc42/07-deployment-view/002-infrastructure-level-2",
							},
						],
					},
					{
						label: "8. Crosscutting Concepts",
						slug: "arc42/08-crosscutting-concepts",
						items: [
							{
								label: "Security and Privacy",
								slug: "arc42/08-crosscutting-concepts/001-security-and-privacy",
							},
							{
								label: "Contracts and Messaging",
								slug: "arc42/08-crosscutting-concepts/002-contracts-and-messaging",
							},
							{
								label: "Validation, Errors, and Resilience",
								slug: "arc42/08-crosscutting-concepts/003-validation-errors-and-resilience",
							},
							{
								label: "Observability",
								slug: "arc42/08-crosscutting-concepts/004-observability",
							},
							{
								label: "AI Governance",
								slug: "arc42/08-crosscutting-concepts/005-ai-governance",
							},
							{
								label: "Testing and Change Safety",
								slug: "arc42/08-crosscutting-concepts/006-testing-and-change-safety",
							},
						],
					},
					{
						label: "9. Architecture Decisions",
						slug: "arc42/09-architecture-decisions",
					},
					{
						label: "10. Quality Requirements",
						slug: "arc42/10-quality-requirements",
						items: [
							{
								label: "Quality Requirements Overview",
								slug: "arc42/10-quality-requirements/001-quality-requirements-overview",
							},
							{
								label: "Quality Scenarios",
								slug: "arc42/10-quality-requirements/002-quality-scenarios",
							},
						],
					},
					{
						label: "11. Risks and Technical Debt",
						slug: "arc42/11-risks-and-technical-debt",
					},
					{
						label: "12. Glossary",
						slug: "arc42/12-glossary",
					},
				],
			},
		],
	},

	mermaid: {
		enableSupportForElkLayout: true,
		iconPacks: ["logos", "material-icon-theme"],
	},

	rss: {
		enabled: false,
		limit: 20,
	},

	visualiser: {
		enabled: true,
		channels: {
			renderMode: "flat",
		},
		architectureGraph: {
			enabled: true,
		},
	},

	logo: {
		alt: "BookWorm Logo",
		src: "/logo.svg",
		text: "BookWorm",
	},

	llmsTxt: {
		enabled: true,
	},

	chat: {
		enabled: false,
	},

	studio: {
		enabled: false,
	},

	cId: "0d4a1bfb-bb8b-4079-9fbc-925a90095fc8",
	tsd: 1792033097041,
	repositoryUrl: "https://github.com/foxminchan/BookWorm",
};
