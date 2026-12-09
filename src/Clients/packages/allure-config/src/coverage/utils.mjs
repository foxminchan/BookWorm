import { existsSync, readdirSync } from "node:fs";
import path from "node:path";

export const formatPct = (pct) => `${Number(pct).toFixed(1)}%`;

export const formatRatio = (covered, total) => {
  if (typeof covered !== "number" || typeof total !== "number" || total <= 0) {
    return null;
  }
  const pct = (covered / total) * 100;
  return `${formatPct(pct)} (${covered}/${total})`;
};

export const collectFilesRecursive = (dir, predicate, results = []) => {
  if (!dir || !existsSync(dir)) {
    return results;
  }

  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const fullPath = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      collectFilesRecursive(fullPath, predicate, results);
    } else if (entry.isFile() && predicate(entry.name, fullPath)) {
      results.push(fullPath);
    }
  }

  return results;
};
