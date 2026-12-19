import { defineFitnessFunction, type FitnessViolation } from "@eventcatalog/fitness";

export default defineFitnessFunction({
	id: "superseded-adrs-have-replacement",
	name: "Superseded ADRs declare supersededBy",
	description:
		"Enforces ADR-BW-018: every ADR with status 'superseded' must declare at least one existing replacement ADR in supersededBy.",
	severity: "error",

	async run({ catalog }) {
		const adrs = (await catalog.getAdrs({ latestOnly: true })) ?? [];
		const adrIds = new Set(adrs.map((a) => a.id));
		const violations: FitnessViolation[] = [];

		for (const adr of adrs) {
			if (adr.status !== "superseded") continue;

			const replacements = (adr.supersededBy ?? []).map((ref) =>
				typeof ref === "string" ? ref : ref.id
			);
			const valid = replacements.filter((id) => adrIds.has(id) && id !== adr.id);
			if (valid.length > 0) continue;

			violations.push({
				message: `Superseded ADR "${adr.name}" (${adr.id}) must reference a valid replacement ADR in supersededBy`,
				resources: [{ type: "adr", id: adr.id, version: adr.version }],
				suggestion: "Add supersededBy: [{ id: <replacement-adr-id> }] to the ADR frontmatter.",
			});
		}

		return violations;
	},
});
