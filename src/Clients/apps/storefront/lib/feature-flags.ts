export type StoredFeatureFlags = {
  copilotEnabled?: boolean;
  gatewayAvailable?: boolean;
};

const FEATURE_FLAGS_KEY = "feature-flags";

export function readStoredFeatureFlags(): StoredFeatureFlags | null {
  try {
    const raw = localStorage.getItem(FEATURE_FLAGS_KEY);
    if (!raw) {
      return null;
    }
    const parsed: unknown = JSON.parse(raw);
    if (typeof parsed !== "object" || parsed === null) {
      return null;
    }
    return parsed as StoredFeatureFlags;
  } catch {
    return null;
  }
}
