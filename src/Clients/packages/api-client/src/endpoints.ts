/**
 * Shared API endpoint path definitions for BookWorm services.
 * Dynamic path builders default to route parameter tokens (e.g. `:id`)
 * so MSW handlers and API clients share a single source of truth.
 */
export const API_ENDPOINTS = {
  basket: {
    root: "/basket/api/v1/baskets",
    wishlist: {
      root: "/basket/api/v1/baskets/wishlist",
      item: (bookId = ":bookId") =>
        `/basket/api/v1/baskets/wishlist/items/${bookId}`,
    },
  },
  catalog: {
    authors: {
      root: "/catalog/api/v1/authors",
      byId: (id = ":id") => `/catalog/api/v1/authors/${id}`,
    },
    books: {
      root: "/catalog/api/v1/books",
      export: "/catalog/api/v1/books/export",
      byId: (id = ":id") => `/catalog/api/v1/books/${id}`,
      similar: (id = ":id") => `/catalog/api/v1/books/${id}/similar`,
      stockAlert: (id = ":id") => `/catalog/api/v1/books/${id}/stock-alert`,
    },
    categories: {
      root: "/catalog/api/v1/categories",
      byId: (id = ":id") => `/catalog/api/v1/categories/${id}`,
    },
    publishers: {
      root: "/catalog/api/v1/publishers",
      byId: (id = ":id") => `/catalog/api/v1/publishers/${id}`,
    },
  },
  chatting: {
    agents: "/chatting/agents",
    agUi: "/chatting/ag-ui",
  },
  ordering: {
    buyers: {
      root: "/ordering/api/v1/buyers",
      me: "/ordering/api/v1/buyers/me",
      address: "/ordering/api/v1/buyers/address",
      byId: (id = ":id") => `/ordering/api/v1/buyers/${id}`,
    },
    dashboard: {
      root: "/ordering/api/v1/dashboard",
      stream: "/ordering/api/v1/dashboard/stream",
    },
    orders: {
      root: "/ordering/api/v1/orders",
      export: "/ordering/api/v1/orders/export",
      byId: (id = ":id") => `/ordering/api/v1/orders/${id}`,
      history: (id = ":id") => `/ordering/api/v1/orders/${id}/history`,
      summary: (id = ":id") => `/ordering/api/v1/orders/${id}/summary`,
      summaryStream: (id = ":id") =>
        `/ordering/api/v1/orders/${id}/summary/stream`,
      cancel: (id = ":id") => `/ordering/api/v1/orders/${id}/cancel`,
      complete: (id = ":id") => `/ordering/api/v1/orders/${id}/complete`,
    },
  },
  orderingWebhooks: {
    subscriptions: {
      root: "/ordering-webhooks/api/v1/webhooks/subscriptions",
      byId: (id = ":id") =>
        `/ordering-webhooks/api/v1/webhooks/subscriptions/${id}`,
      rotateSecret: (id = ":id") =>
        `/ordering-webhooks/api/v1/webhooks/subscriptions/${id}/rotate-secret`,
      deliveries: (subscriptionId = ":subscriptionId") =>
        `/ordering-webhooks/api/v1/webhooks/subscriptions/${subscriptionId}/deliveries`,
    },
    deliveries: {
      replay: (id = ":id") =>
        `/ordering-webhooks/api/v1/webhooks/deliveries/${id}/replay`,
    },
  },
  rating: {
    feedbacks: {
      root: "/rating/api/v1/feedbacks",
      byId: (id = ":id") => `/rating/api/v1/feedbacks/${id}`,
      summarize: (bookId = ":bookId") =>
        `/rating/api/v1/feedbacks/${bookId}/summarize`,
    },
  },
} as const;
