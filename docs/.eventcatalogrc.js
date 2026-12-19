export default {
	ignorePatterns: ["**/skills/**"],
	overrides: [
		{
			files: ["*PresidioAPI*"],
			rules: {
				"refs/file-exists": "off",
			},
		},
		{
			files: ["*ListBooks*"],
			rules: {
				"schema/required-fields": "off",
			},
		},
	],
};
