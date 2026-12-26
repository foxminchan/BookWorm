import { useCallback, useReducer } from "react";

import useCreateFeedback from "@workspace/api-hooks/rating/useCreateFeedback";
import useFeedbacks from "@workspace/api-hooks/rating/useFeedbacks";
import useSummaryFeedback from "@workspace/api-hooks/rating/useSummaryFeedback";
import { toast } from "@workspace/ui/components/sonner";

import { getReviewSortParams } from "@/lib/pattern";

import {
  bookDetailReducer,
  initialBookDetailState,
} from "../book-detail-reducer";

const REVIEWS_PER_PAGE = 5;

export function useBookReviews(bookId: string) {
  const [state, dispatch] = useReducer(
    bookDetailReducer,
    initialBookDetailState,
  );

  const sortParams = getReviewSortParams(state.sortBy);

  const { data: feedbacksData, isLoading: isLoadingFeedbacks } = useFeedbacks({
    bookId,
    pageSize: REVIEWS_PER_PAGE,
    pageIndex: state.currentPage,
    orderBy: sortParams.orderBy,
    isDescending: sortParams.isDescending,
  });
  const {
    data: summaryData,
    isLoading: isSummarizing,
    refetch: refetchSummary,
  } = useSummaryFeedback(bookId, { enabled: false });
  const createFeedbackMutation = useCreateFeedback();

  const feedbacks = feedbacksData?.items ?? [];
  const totalCount = feedbacksData?.totalCount ?? 0;
  const totalPages = Math.ceil(totalCount / REVIEWS_PER_PAGE);

  const handleSortChange = useCallback(
    (newSort: "newest" | "highest" | "lowest") => {
      dispatch({ type: "SET_SORT", sortBy: newSort });
    },
    [],
  );

  const handlePageChange = useCallback((page: number) => {
    dispatch({ type: "SET_PAGE", page });
  }, []);

  const handleToggleReviewForm = useCallback(() => {
    dispatch({ type: "TOGGLE_REVIEW_FORM" });
  }, []);

  const handleReviewFieldChange = useCallback(
    (field: string, value: string | number) => {
      dispatch({ type: "UPDATE_REVIEW", field, value });
    },
    [],
  );

  const handleSummarize = () => {
    refetchSummary();
  };

  const handleSubmitReview = () => {
    createFeedbackMutation.mutate(
      {
        ...state.newReview,
        bookId,
      },
      {
        onSuccess: () => {
          dispatch({ type: "RESET_REVIEW" });
          toast.success("Review submitted");
        },
        onError: () => {
          toast.error("Failed to submit review");
        },
      },
    );
  };

  return {
    feedbacks,
    isLoadingFeedbacks,
    sortBy: state.sortBy,
    currentPage: state.currentPage,
    totalPages,
    isSummarizing,
    summary: summaryData?.summary,
    showReviewForm: state.showReviewForm,
    reviewForm: {
      firstName: state.newReview.firstName || "",
      lastName: state.newReview.lastName || "",
      comment: state.newReview.comment || "",
      rating: state.newReview.rating,
      isSubmitting: createFeedbackMutation.isPending,
      onChange: handleReviewFieldChange,
      onSubmit: handleSubmitReview,
    },
    handleSortChange,
    handlePageChange,
    handleToggleReviewForm,
    handleSummarize,
  };
}
