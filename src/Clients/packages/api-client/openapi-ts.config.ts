import { defineConfig } from "@hey-api/openapi-ts";

const services = ["basket", "catalog", "ordering", "rating"] as const;

export default defineConfig(
  services.map((service) => ({
    input: `./specs/${service}.openapi.yaml`,
    output: {
      path: `./src/generated/${service}`,
      module: {
        extension: null,
      },
    },
    plugins: [
      {
        name: "@hey-api/client-ky",
        runtimeConfigPath: `./src/clients/${service}`,
      },
      "@hey-api/typescript",
      "@hey-api/sdk",
      {
        name: "@tanstack/react-query",
        queryOptions: true,
        mutationOptions: true,
      },
      {
        name: "valibot",
        definitions: true,
        requests: true,
        responses: true,
      },
    ],
  })),
);
