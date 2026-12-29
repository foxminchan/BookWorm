import { apiClient } from "./client";
import apiConfig from "./config";

export type ServicePrefix =
  "basket" | "catalog" | "ordering" | "ordering-webhooks" | "rating";

export const createServiceClientConfig =
  (service: ServicePrefix) =>
  <T extends object>(config?: T) => {
    const base =
      process.env.NODE_ENV === "test"
        ? ""
        : apiConfig.baseUrl.replace(/\/$/, "");
    return {
      ...config,
      baseUrl: `${base}/${service}`,
      ky: apiClient.getKyInstance(),
    };
  };
