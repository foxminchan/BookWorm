import { defineFitnessFunction, type FitnessViolation } from "@eventcatalog/fitness";

export default defineFitnessFunction({
	id: "no-cross-domain-store-access",
	name: "Services and agents only access data stores in their own subdomain",
	description:
		"Enforces bounded-context data isolation: no service or agent may read from or write to a data store owned by a different subdomain.",
	severity: "error",

	async run({ catalog }) {
		const [domains, systems, services, agents, stores] = await Promise.all([
			catalog.getDomains({ latestOnly: true }),
			catalog.getSystems({ latestOnly: true }),
			catalog.getServices({ latestOnly: true }),
			catalog.getAgents({ latestOnly: true }),
			catalog.getDataStores({ latestOnly: true }),
		]);

		const systemToDomain = new Map<string, string>();
		const resourceToDomain = new Map<string, string>();

		for (const domain of domains ?? []) {
			if (domain.id === "bookworm") continue;
			for (const sys of domain.systems ?? []) {
				systemToDomain.set(sys.id, domain.id);
			}
			for (const svc of domain.services ?? []) {
				resourceToDomain.set(`service:${svc.id}`, domain.id);
			}
			for (const agent of domain.agents ?? []) {
				resourceToDomain.set(`agent:${agent.id}`, domain.id);
			}
			for (const store of domain.containers ?? []) {
				resourceToDomain.set(`container:${store.id}`, domain.id);
			}
		}

		for (const sys of systems ?? []) {
			const domainId = systemToDomain.get(sys.id);
			if (!domainId) continue;
			for (const svc of sys.services ?? []) {
				resourceToDomain.set(`service:${svc.id}`, domainId);
			}
			for (const agent of sys.agents ?? []) {
				resourceToDomain.set(`agent:${agent.id}`, domainId);
			}
			for (const store of sys.containers ?? []) {
				resourceToDomain.set(`container:${store.id}`, domainId);
			}
		}

		const storeById = new Map((stores ?? []).map((s) => [s.id, s]));
		const violations: FitnessViolation[] = [];

		const participants = [
			...(services ?? []).map((resource) => ({ type: "service" as const, resource })),
			...(agents ?? []).map((resource) => ({ type: "agent" as const, resource })),
		];

		for (const { type, resource } of participants) {
			const ownerDomain = resourceToDomain.get(`${type}:${resource.id}`);
			if (!ownerDomain) continue;

			const accessed = [
				...(resource.readsFrom ?? []).map((s) => ({ mode: "reads from", id: s.id })),
				...(resource.writesTo ?? []).map((s) => ({ mode: "writes to", id: s.id })),
			];

			for (const { mode, id: storeId } of accessed) {
				const storeDomain = resourceToDomain.get(`container:${storeId}`);
				if (!storeDomain || storeDomain === ownerDomain) continue;

				const store = storeById.get(storeId);
				violations.push({
					message: `${resource.name} (${ownerDomain}) ${mode} ${store?.name ?? storeId} (${storeDomain})`,
					resources: [
						{ type, id: resource.id, version: resource.version },
						{ type: "container", id: storeId, version: store?.version },
					],
					suggestion:
						"Access data across bounded contexts through published APIs, gRPC contracts, or integration events instead of sharing data stores.",
				});
			}
		}

		return violations;
	},
});
