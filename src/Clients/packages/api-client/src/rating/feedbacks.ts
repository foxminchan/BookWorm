import type {
  ApproveFeedbackRequest,
  CreateFeedbackRequest,
  Feedback,
  FeedbackSummary,
  ListFeedbacksQuery,
  ListModerationQueueQuery,
  RejectFeedbackRequest,
} from "@workspace/types/rating";
import type { PagedResult } from "@workspace/types/shared";

import { getHeaderValue, HttpHeaders } from "../client";
import {
  approveFeedbackEndpoint,
  createFeedbackEndpoint,
  deleteFeedbackEndpoint,
  listFeedbacksEndpoint,
  listModerationQueueEndpoint,
  rejectFeedbackEndpoint,
  summarizeFeedbackEndpoint,
} from "../generated/rating/sdk.gen";

const feedbacksApiClient = {
  async list(
    query?: ListFeedbacksQuery,
    signal?: AbortSignal,
  ): Promise<PagedResult<Feedback>> {
    const { data, response } = await listFeedbacksEndpoint({
      query: query as never,
      signal,
      throwOnError: true,
    });

    return {
      items: data as Feedback[],
      totalCount: Number(
        getHeaderValue(response.headers, HttpHeaders.PaginationCount) || 0,
      ),
      link: getHeaderValue(response.headers, HttpHeaders.Link),
    };
  },

  async create(request: CreateFeedbackRequest): Promise<Feedback> {
    const { data } = await createFeedbackEndpoint({
      body: {
        ...request,
        comment: request.comment ?? null,
        firstName: request.firstName ?? null,
        lastName: request.lastName ?? null,
      },
      throwOnError: true,
    });
    return data as unknown as Feedback;
  },

  async delete(id: string): Promise<void> {
    await deleteFeedbackEndpoint({ path: { id }, throwOnError: true });
  },

  async summary(
    bookId: string,
    signal?: AbortSignal,
  ): Promise<FeedbackSummary> {
    const { data } = await summarizeFeedbackEndpoint({
      path: { id: bookId },
      signal,
      throwOnError: true,
    });
    return data as FeedbackSummary;
  },

  async listModerationQueue(
    query?: ListModerationQueueQuery,
    signal?: AbortSignal,
  ): Promise<PagedResult<Feedback>> {
    const { data, response } = await listModerationQueueEndpoint({
      query: query as never,
      signal,
      throwOnError: true,
    });

    return {
      items: data as Feedback[],
      totalCount: Number(
        getHeaderValue(response.headers, HttpHeaders.PaginationCount) || 0,
      ),
      link: getHeaderValue(response.headers, HttpHeaders.Link),
    };
  },

  async approve(request: ApproveFeedbackRequest): Promise<void> {
    await approveFeedbackEndpoint({
      path: { id: request.id },
      query: request.bookId ? { bookId: request.bookId } : undefined,
      throwOnError: true,
    });
  },

  async reject(request: RejectFeedbackRequest): Promise<void> {
    await rejectFeedbackEndpoint({
      path: { id: request.id },
      query: request.bookId ? { bookId: request.bookId } : undefined,
      body: request.reason ? { reason: request.reason } : undefined,
      throwOnError: true,
    });
  },
};

export default feedbacksApiClient;
