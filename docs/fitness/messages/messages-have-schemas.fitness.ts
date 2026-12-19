import { defineFitnessFunction, type FitnessViolation } from "@eventcatalog/fitness";

export default defineFitnessFunction({
	id: "messages-have-schemas",
	name: "All latest messages have a valid schema",
	description:
		"Every latest event, command, and query must define a schema file so Schema Explorer and contract governance stay accurate.",
	severity: "error",

	async run({ catalog }) {
		const [events, commands, queries] = await Promise.all([
			catalog.getEvents({ latestOnly: true }),
			catalog.getCommands({ latestOnly: true }),
			catalog.getQueries({ latestOnly: true }),
		]);

		const messages = [
			...(events ?? []).map((m) => ({ type: "event" as const, m })),
			...(commands ?? []).map((m) => ({ type: "command" as const, m })),
			...(queries ?? []).map((m) => ({ type: "query" as const, m })),
		];

		const violations: FitnessViolation[] = [];
		for (const { type, m } of messages) {
			const schemaInfo = await catalog.getSchemaForMessage(m.id, m.version);
			if (schemaInfo?.schema) continue;

			violations.push({
				message: `${type} "${m.name}" (${m.id}) is missing a resolvable schema`,
				resources: [{ type, id: m.id, version: m.version }],
				suggestion: "Set schemaPath in frontmatter and provide a valid schema file.",
			});
		}

		return violations;
	},
});
