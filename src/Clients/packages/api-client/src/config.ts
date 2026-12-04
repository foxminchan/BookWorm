import type { Options } from "ky";

import { DEFAULT_GATEWAY_URL } from "@workspace/utils/constants";

import { HttpHeaders } from "./headers";

const getBrowserOrigin = (): string | undefined => {
  if (process.env.NODE_ENV === "test" || globalThis.window === undefined) {
    return undefined;
  }

  const { origin } = globalThis.location;
  return origin && origin !== "null" ? origin : undefined;
};

const getBaseUrl = (): string => {
  return (
    process.env.NEXT_PUBLIC_GATEWAY_HTTPS ||
    process.env.NEXT_PUBLIC_GATEWAY_HTTP ||
    getBrowserOrigin() ||
    DEFAULT_GATEWAY_URL
  );
};

export type ApiClientConfig = Options & {
  baseUrl: string;
};

const defaultConfig: ApiClientConfig = {
  baseUrl: getBaseUrl(),
  credentials: "include",
  timeout: 30_000,
  headers: {
    [HttpHeaders.Accept]: "application/json",
  },
};

const apiConfigs: Record<string, ApiClientConfig> = {
  default: defaultConfig,
  test: {
    ...defaultConfig,
    timeout: 10_000,
  },
};

const getApiConfig = (): ApiClientConfig => {
  const nodeEnv: string = process.env.NODE_ENV || "development";
  return apiConfigs[nodeEnv] ?? defaultConfig;
};

const apiConfig = getApiConfig();

export default apiConfig;
