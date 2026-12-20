import { createElement, type PropsWithChildren } from "react";

import { QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import authorsApiClient from "@workspace/api-client/catalog/authors";
import useCreateAuthor from "@workspace/api-hooks/catalog/authors/useCreateAuthor";
import { catalogKeys } from "@workspace/api-hooks/keys";
import { getQueryClient } from "@workspace/api-hooks/query-client";

import { createTestQueryClient } from "@/__tests__/utils/test-utils";

describe("api-hooks TanStack Query enhancements", () => {
  it("preserves cache invalidation when caller passes onSuccess to mutation hook", async () => {
    const client = createTestQueryClient();
    const invalidateSpy = vi.spyOn(client, "invalidateQueries");
    const createdAuthor = { id: "author-1", name: "Ada Lovelace" };
    vi.spyOn(authorsApiClient, "create").mockResolvedValueOnce(createdAuthor);

    const callerOnSuccess = vi.fn();

    const wrapper = ({ children }: PropsWithChildren) =>
      createElement(QueryClientProvider, { client }, children);

    const { result } = renderHook(
      () => useCreateAuthor({ onSuccess: callerOnSuccess }),
      { wrapper },
    );

    act(() => {
      result.current.mutate({ name: "Ada Lovelace" });
    });

    await waitFor(() => expect(result.current.isSuccess).toBe(true));

    expect(invalidateSpy).toHaveBeenCalledWith({
      queryKey: catalogKeys.authors.lists(),
    });
    expect(callerOnSuccess).toHaveBeenCalledWith(
      createdAuthor,
      { name: "Ada Lovelace" },
      undefined,
      expect.objectContaining({ client }),
    );
  });

  it("disables QueryClient retries so api-client owns transient retry budget", () => {
    const client = getQueryClient();
    const retry = client.getDefaultOptions().queries?.retry;

    expect(retry).toBe(false);
  });
});
