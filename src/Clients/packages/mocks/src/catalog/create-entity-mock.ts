import { http, HttpResponse } from "msw";
import * as v from "valibot";

import { formatValidationErrors } from "@workspace/utils/validation";

import {
  createNotFoundResponse,
  createValidationErrorResponse,
  mockUrl,
} from "../helpers/index";

export type CatalogEntity = {
  id: string;
  name?: string | null;
};

/**
 * Creates an in-memory CRUD store for a catalog entity (`Author`, `Category`, `Publisher`).
 * @param initialItems - Seed items copied into the store and restored on `reset()`.
 * @returns Store exposing `list`, `get`, `create`, `update`, `delete`, and `reset`.
 */
export function createCatalogEntityStore<T extends CatalogEntity>(
  initialItems: readonly T[],
) {
  let items: T[] = [...initialItems];

  return {
    list(): T[] {
      return [...items];
    },

    get(id: string): T | undefined {
      return items.find((item) => item.id === id);
    },

    create(name: string, id?: string): string {
      const newId = id || crypto.randomUUID();
      items.push({ id: newId, name } as T);
      return newId;
    },

    update(id: string, name: string): boolean {
      const index = items.findIndex((item) => item.id === id);
      if (index === -1) return false;

      items[index] = { id, name } as T;
      return true;
    },

    delete(id: string): boolean {
      const index = items.findIndex((item) => item.id === id);
      if (index === -1) return false;

      items.splice(index, 1);
      return true;
    },

    reset(): void {
      items = [...initialItems];
    },
  };
}

type CatalogEntityHandlersOptions<
  T extends CatalogEntity,
  TCreate extends { name: string },
  TUpdate extends { id: string; name: string },
> = {
  entityName: string;
  endpoints: {
    root: string;
    byId: () => string;
  };
  store: ReturnType<typeof createCatalogEntityStore<T>>;
  createSchema: v.GenericSchema<unknown, TCreate>;
  updateSchema: v.GenericSchema<unknown, TUpdate>;
};

/**
 * Creates GET/POST/PUT/DELETE MSW handlers for a catalog entity.
 * @param options - Entity metadata, endpoint paths, backing store, and Valibot schemas.
 * @param options.entityName - Display name used in 404/error responses.
 * @param options.endpoints - Root and item endpoint builders.
 * @param options.store - In-memory store created by {@link createCatalogEntityStore}.
 * @param options.createSchema - Valibot schema validating `POST` bodies.
 * @param options.updateSchema - Valibot schema validating `PUT` bodies.
 * @returns Array of MSW request handlers for the entity.
 */
export function createCatalogEntityHandlers<
  T extends CatalogEntity,
  TCreate extends { name: string },
  TUpdate extends { id: string; name: string },
>({
  entityName,
  endpoints,
  store,
  createSchema,
  updateSchema,
}: CatalogEntityHandlersOptions<T, TCreate, TUpdate>) {
  return [
    http.get<never, never, T[]>(mockUrl(endpoints.root), () => {
      return HttpResponse.json(store.list(), { status: 200 });
    }),

    http.post<never, TCreate>(mockUrl(endpoints.root), async ({ request }) => {
      const body = await request.json();
      const result = v.safeParse(createSchema, body);

      if (!result.success) {
        return HttpResponse.json(
          formatValidationErrors({ issues: result.issues }),
          { status: 400 },
        );
      }

      const newId = store.create(result.output.name);
      return HttpResponse.json(newId, { status: 200 });
    }),

    http.put<never, TUpdate>(mockUrl(endpoints.root), async ({ request }) => {
      const body = await request.json();
      const result = v.safeParse(updateSchema, body);

      if (!result.success) {
        return HttpResponse.json(
          formatValidationErrors({ issues: result.issues }),
          { status: 400 },
        );
      }

      const updated = store.update(result.output.id, result.output.name);
      if (!updated) {
        return createNotFoundResponse(entityName);
      }

      return new HttpResponse(null, { status: 204 });
    }),

    http.delete<{ id: string }>(mockUrl(endpoints.byId()), ({ params }) => {
      const { id } = params;

      if (!id) {
        return createValidationErrorResponse({
          Id: ["'Id' must not be empty."],
        });
      }

      const deleted = store.delete(id);
      if (!deleted) {
        return createNotFoundResponse(entityName);
      }

      return new HttpResponse(null, { status: 204 });
    }),
  ];
}
