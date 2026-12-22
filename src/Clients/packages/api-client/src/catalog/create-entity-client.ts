export type CatalogEntityClient<TEntity, TCreate, TUpdate> = {
  list(signal?: AbortSignal): Promise<TEntity[]>;
  create(request: TCreate): Promise<TEntity>;
  update(request: TUpdate): Promise<TEntity>;
  delete(id: string): Promise<void>;
};

type ListEndpoint = (options: {
  signal?: AbortSignal;
  throwOnError: true;
}) => Promise<{ data: unknown }>;

type MutateEndpoint<TRequest> = (options: {
  body: TRequest;
  throwOnError: true;
}) => Promise<{ data: unknown }>;

type DeleteEndpoint = (options: {
  path: { id: string };
  throwOnError: true;
}) => Promise<unknown>;

/**
 * Creates a typed CRUD client wrapper around generated catalog entity endpoints.
 * All requests set `throwOnError: true` so failures reject with `HTTPError`.
 * @param endpoints - Generated `list`, `create`, `update`, and `delete` endpoint functions.
 * @returns A typed {@link CatalogEntityClient} exposing `list`, `create`, `update`, and `delete`.
 */
export function createCatalogEntityClient<
  TEntity,
  TCreate,
  TUpdate,
>(endpoints: {
  list: ListEndpoint;
  create: MutateEndpoint<TCreate>;
  update: MutateEndpoint<TUpdate>;
  delete: DeleteEndpoint;
}): CatalogEntityClient<TEntity, TCreate, TUpdate> {
  return {
    async list(signal?: AbortSignal): Promise<TEntity[]> {
      const { data } = await endpoints.list({ signal, throwOnError: true });
      return data as TEntity[];
    },

    async create(request: TCreate): Promise<TEntity> {
      const { data } = await endpoints.create({
        body: request,
        throwOnError: true,
      });
      return data as TEntity;
    },

    async update(request: TUpdate): Promise<TEntity> {
      const { data } = await endpoints.update({
        body: request,
        throwOnError: true,
      });
      return data as TEntity;
    },

    async delete(id: string): Promise<void> {
      await endpoints.delete({ path: { id }, throwOnError: true });
    },
  };
}
