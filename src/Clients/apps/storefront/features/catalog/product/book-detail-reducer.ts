import { match } from "ts-pattern";

import type { CreateFeedbackRequest } from "@workspace/types/rating";

export const INITIAL_REVIEW: Omit<CreateFeedbackRequest, "bookId"> = {
  firstName: "",
  lastName: "",
  comment: "",
  rating: 0,
};

export type BookDetailState = {
  showReviewForm: boolean;
  currentPage: number;
  showRemoveDialog: boolean;
  sortBy: "newest" | "highest" | "lowest";
  newReview: Omit<CreateFeedbackRequest, "bookId">;
};

export type BookDetailAction =
  | { type: "TOGGLE_REVIEW_FORM" }
  | { type: "HIDE_REVIEW_FORM" }
  | { type: "SET_PAGE"; page: number }
  | { type: "SHOW_REMOVE_DIALOG" }
  | { type: "HIDE_REMOVE_DIALOG" }
  | { type: "SET_SORT"; sortBy: "newest" | "highest" | "lowest" }
  | { type: "UPDATE_REVIEW"; field: string; value: string | number }
  | { type: "RESET_REVIEW" };

export const initialBookDetailState: BookDetailState = {
  showReviewForm: false,
  currentPage: 1,
  showRemoveDialog: false,
  sortBy: "newest",
  newReview: INITIAL_REVIEW,
};

/**
 * Reducer managing review form visibility, pagination, sort order, draft fields,
 * and delete-confirmation dialog state on the book detail page.
 * @param state - Current book detail UI state.
 * @param action - Dispatched state transition action.
 * @returns The next book detail UI state.
 */
export function bookDetailReducer(
  state: BookDetailState,
  action: BookDetailAction,
): BookDetailState {
  return match(action)
    .with({ type: "TOGGLE_REVIEW_FORM" }, () => ({
      ...state,
      showReviewForm: !state.showReviewForm,
    }))
    .with({ type: "HIDE_REVIEW_FORM" }, () => ({
      ...state,
      showReviewForm: false,
    }))
    .with({ type: "SET_PAGE" }, ({ page }) => ({
      ...state,
      currentPage: page,
    }))
    .with({ type: "SHOW_REMOVE_DIALOG" }, () => ({
      ...state,
      showRemoveDialog: true,
    }))
    .with({ type: "HIDE_REMOVE_DIALOG" }, () => ({
      ...state,
      showRemoveDialog: false,
    }))
    .with({ type: "SET_SORT" }, ({ sortBy }) => ({
      ...state,
      sortBy,
      currentPage: 1,
    }))
    .with({ type: "UPDATE_REVIEW" }, ({ field, value }) => ({
      ...state,
      newReview: { ...state.newReview, [field]: value },
    }))
    .with({ type: "RESET_REVIEW" }, () => ({
      ...state,
      newReview: INITIAL_REVIEW,
      showReviewForm: false,
    }))
    .otherwise(() => state);
}
