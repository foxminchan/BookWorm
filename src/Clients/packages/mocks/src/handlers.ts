import type { RequestHandler } from "msw";

import { authHandlers } from "./auth/handlers";
import { basketHandlers } from "./basket/index";
import { authorsHandlers } from "./catalog/authors/index";
import { booksHandlers } from "./catalog/books/index";
import { categoriesHandlers } from "./catalog/categories/index";
import { publishersHandlers } from "./catalog/publishers/index";
import { buyersHandlers } from "./ordering/buyers/index";
import { dashboardHandlers } from "./ordering/dashboard";
import { ordersHandlers } from "./ordering/orders/index";
import { webhooksHandlers } from "./ordering/webhooks/index";
import { feedbacksHandlers } from "./rating/index";

/** All MSW request handlers aggregated from every service domain. */
export const allHandlers: RequestHandler[] = [
  ...authHandlers,
  ...authorsHandlers,
  ...categoriesHandlers,
  ...publishersHandlers,
  ...booksHandlers,
  ...basketHandlers,
  ...buyersHandlers,
  ...dashboardHandlers,
  ...ordersHandlers,
  ...webhooksHandlers,
  ...feedbacksHandlers,
];
