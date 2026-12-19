import { defineFitnessFunction, type FitnessViolation } from "@eventcatalog/fitness";

export default defineFitnessFunction({
	id: "resources-have-valid-team-owners",
	name: "Catalog resources have valid team or user owners",
	description:
		"Every latest domain, system, agent, channel, container, entity, flow, and ADR must declare at least one valid team or user owner.",
	severity: "error",

	async run({ catalog }) {
		const [teams, users, domains, systems, agents, channels, stores, entities, flows, adrs] =
			await Promise.all([
				catalog.getTeams(),
				catalog.getUsers(),
				catalog.getDomains({ latestOnly: true }),
				catalog.getSystems({ latestOnly: true }),
				catalog.getAgents({ latestOnly: true }),
				catalog.getChannels({ latestOnly: true }),
				catalog.getDataStores({ latestOnly: true }),
				catalog.getEntities({ latestOnly: true }),
				catalog.getFlows({ latestOnly: true }),
				catalog.getAdrs({ latestOnly: true }),
			]);

		const validOwners = new Set([
			...(teams ?? []).map((t) => t.id),
			...(users ?? []).map((u) => u.id),
		]);

		const groups: Array<{
			type: "domain" | "system" | "agent" | "channel" | "container" | "entity" | "flow" | "adr";
			items: Array<{ id: string; name?: string; version?: string; owners?: string[] }>;
		}> = [
			{ type: "domain", items: domains ?? [] },
			{ type: "system", items: systems ?? [] },
			{ type: "agent", items: agents ?? [] },
			{ type: "channel", items: channels ?? [] },
			{ type: "container", items: stores ?? [] },
			{ type: "entity", items: entities ?? [] },
			{ type: "flow", items: flows ?? [] },
			{ type: "adr", items: adrs ?? [] },
		];

		const violations: FitnessViolation[] = [];
		for (const { type, items } of groups) {
			for (const item of items) {
				const matched = (item.owners ?? []).filter((o) => validOwners.has(o));
				if (matched.length > 0) continue;

				violations.push({
					message: `${type} "${item.name ?? item.id}" has no valid team or user owner`,
					resources: [{ type, id: item.id, version: item.version }],
					details: item.owners?.length ? `Unknown owners: ${item.owners.join(", ")}` : undefined,
					suggestion: "Assign at least one valid team or user ID in the resource owners field.",
				});
			}
		}

		return violations;
	},
});
