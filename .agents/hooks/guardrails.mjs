const emit = (output) => {
  process.stdout.write(JSON.stringify(output));
};

try {
  const raw = await Bun.stdin.text();
  const input = raw.trim() ? JSON.parse(raw) : {};
  const toolName = input.toolCall?.name ?? "";
  const args = input.toolCall?.args ?? {};

  if (toolName === "edit_file" || toolName === "write_file") {
    const filePath = String(args.Path ?? "")
      .replaceAll("\\", "/")
      .toLowerCase();

    if (
      filePath.endsWith("/global.json") ||
      filePath.endsWith("/nuget.config") ||
      filePath === "global.json" ||
      filePath === "nuget.config"
    ) {
      emit({
        decision: "ask",
        reason:
          "AGENTS.md: Do not modify global.json or NuGet.config unless explicitly asked.",
      });
      process.exit(0);
    }

    if (
      filePath.endsWith("/package-lock.json") ||
      filePath.endsWith("/pnpm-lock.yaml") ||
      filePath.endsWith("/yarn.lock") ||
      filePath === "package-lock.json" ||
      filePath === "pnpm-lock.yaml" ||
      filePath === "yarn.lock"
    ) {
      emit({
        decision: "deny",
        reason:
          "BookWorm uses Bun-managed lockfiles only. Do not create npm, pnpm, or yarn lockfiles.",
      });
      process.exit(0);
    }
  }

  if (toolName === "run_command") {
    const cmd = String(args.CommandLine ?? "");

    if (/(?:^|[;&|]\s*)(?:npm|pnpm|yarn)\s+/i.test(cmd)) {
      emit({
        decision: "deny",
        reason: "Use bun / bun run instead of npm, pnpm, or yarn in BookWorm.",
      });
      process.exit(0);
    }

    if (/\b(?:aspire\s+start|mise\s+run\s+run)\b/i.test(cmd)) {
      emit({
        decision: "ask",
        reason:
          "AGENTS.md: Do not start the Aspire AppHost unless explicitly requested for runtime validation.",
      });
      process.exit(0);
    }
  }

  emit({ decision: "allow" });
} catch {
  emit({ decision: "allow" });
}
