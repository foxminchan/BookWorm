export const basketKeys = {
  all: ["basket"] as const,
  detail: () => [...basketKeys.all, "detail"] as const,
  wishlist: () => [...basketKeys.all, "wishlist"] as const,
};

const catalogBase = ["catalog"] as const;

export const catalogKeys = {
  all: catalogBase,

  books: {
    all: [...catalogBase, "books"] as const,
    lists: () => [...catalogBase, "books", "list"] as const,
    list: (query?: unknown) =>
      [...catalogBase, "books", "list", query] as const,
    details: () => [...catalogBase, "books", "detail"] as const,
    detail: (id: string) => [...catalogBase, "books", "detail", id] as const,
    similar: (id: string, limit = 4) =>
      [...catalogBase, "books", "similar", id, limit] as const,
    stockAlert: (id: string) =>
      [...catalogBase, "books", "stock-alert", id] as const,
  },

  authors: {
    all: [...catalogBase, "authors"] as const,
    lists: () => [...catalogBase, "authors", "list"] as const,
    list: () => [...catalogBase, "authors", "list"] as const,
    details: () => [...catalogBase, "authors", "detail"] as const,
    detail: (id: string) => [...catalogBase, "authors", "detail", id] as const,
  },

  categories: {
    all: [...catalogBase, "categories"] as const,
    lists: () => [...catalogBase, "categories", "list"] as const,
    list: () => [...catalogBase, "categories", "list"] as const,
    details: () => [...catalogBase, "categories", "detail"] as const,
    detail: (id: string) =>
      [...catalogBase, "categories", "detail", id] as const,
  },

  publishers: {
    all: [...catalogBase, "publishers"] as const,
    lists: () => [...catalogBase, "publishers", "list"] as const,
    list: () => [...catalogBase, "publishers", "list"] as const,
    details: () => [...catalogBase, "publishers", "detail"] as const,
    detail: (id: string) =>
      [...catalogBase, "publishers", "detail", id] as const,
  },
};

const orderingBase = ["ordering"] as const;

export const orderingKeys = {
  all: orderingBase,

  dashboard: (userId?: string) =>
    [...orderingBase, "dashboard", userId] as const,

  orders: {
    all: [...orderingBase, "orders"] as const,
    lists: () => [...orderingBase, "orders", "list"] as const,
    list: (query?: unknown) =>
      [...orderingBase, "orders", "list", query] as const,
    details: () => [...orderingBase, "orders", "detail"] as const,
    detail: (id: string) => [...orderingBase, "orders", "detail", id] as const,
    history: (id: string) =>
      [...orderingBase, "orders", "history", id] as const,
    summary: (id: string, query?: unknown) =>
      [...orderingBase, "orders", "summary", id, query] as const,
  },

  buyers: {
    all: [...orderingBase, "buyers"] as const,
    lists: () => [...orderingBase, "buyers", "list"] as const,
    list: (query?: unknown) =>
      [...orderingBase, "buyers", "list", query] as const,
    details: () => [...orderingBase, "buyers", "detail"] as const,
    detail: (id: string) => [...orderingBase, "buyers", "detail", id] as const,
    current: () => [...orderingBase, "buyers", "current"] as const,
  },

  webhooks: {
    all: [...orderingBase, "webhooks"] as const,
    signingKeys: () => [...orderingBase, "webhooks", "signing-keys"] as const,
    subscriptions: {
      all: [...orderingBase, "webhooks", "subscriptions"] as const,
      lists: () =>
        [...orderingBase, "webhooks", "subscriptions", "list"] as const,
      list: (query?: unknown) =>
        [...orderingBase, "webhooks", "subscriptions", "list", query] as const,
      details: () =>
        [...orderingBase, "webhooks", "subscriptions", "detail"] as const,
      detail: (id: string) =>
        [...orderingBase, "webhooks", "subscriptions", "detail", id] as const,
    },
    deliveries: {
      all: [...orderingBase, "webhooks", "deliveries"] as const,
      lists: (subscriptionId: string) =>
        [
          ...orderingBase,
          "webhooks",
          "deliveries",
          subscriptionId,
          "list",
        ] as const,
      list: (subscriptionId: string, query?: unknown) =>
        [
          ...orderingBase,
          "webhooks",
          "deliveries",
          subscriptionId,
          "list",
          query,
        ] as const,
    },
  },
};

const ratingBase = ["rating"] as const;

export const ratingKeys = {
  all: ratingBase,
  feedbacks: {
    all: [...ratingBase, "feedbacks"] as const,
    lists: () => [...ratingBase, "feedbacks", "list"] as const,
    list: (query?: unknown) =>
      [...ratingBase, "feedbacks", "list", query] as const,
    details: () => [...ratingBase, "feedbacks", "detail"] as const,
    detail: (id: string) => [...ratingBase, "feedbacks", "detail", id] as const,
    byBook: (bookId: string, params?: unknown) =>
      [...ratingBase, "feedbacks", "book", bookId, params] as const,
    summary: (bookId: string) =>
      [...ratingBase, "feedbacks", "summary", bookId] as const,
    moderation: (query?: unknown) =>
      [...ratingBase, "feedbacks", "moderation", query] as const,
    moderationAll: () => [...ratingBase, "feedbacks", "moderation"] as const,
  },
};
