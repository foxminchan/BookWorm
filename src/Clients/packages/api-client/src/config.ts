import { DEFAULT_GATEWAY_URL } from "@workspace/utils/constants";

import type { AxiosRequestConfig } from "./global";
import { HttpHeaders } from "./headers";

const getBrowserOrigin = (): string | undefined => {
  if (process.env.NODE_ENV === "test" || globalThis.window === undefined) {
    return undefined;
  }

  const { origin } = globalThis.location;
  return origin && origin !== "null" ? origin : undefined;
};

export const getBaseURL = (): string => {
  return (
    process.env.NEXT_PUBLIC_GATEWAY_HTTPS ||
    process.env.NEXT_PUBLIC_GATEWAY_HTTP ||
    getBrowserOrigin() ||
    DEFAULT_GATEWAY_URL
  );
};

const defaultConfig: AxiosRequestConfig = {
  baseURL: getBaseURL(),
  withCredentials: false,
  timeout: 30000,
  headers: {
    [HttpHeaders.Accept]: "application/json",
  },
  paramsSerializer: {
    indexes: null,
  },
};

const axiosConfigs: Record<string, AxiosRequestConfig> = {
  default: defaultConfig,
  test: {
    ...defaultConfig,
    timeout: 10000,
  },
};

const getAxiosConfig = (): AxiosRequestConfig => {
  const nodeEnv: string = process.env.NODE_ENV || "development";
  return axiosConfigs[nodeEnv] ?? defaultConfig;
};

const axiosConfig = getAxiosConfig();

export default axiosConfig;
