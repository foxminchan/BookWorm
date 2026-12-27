export type ModerationStatus = "Approved" | "Pending" | "Flagged" | "Rejected";

export type Feedback = {
  id: string;
  firstName?: string | null;
  lastName?: string | null;
  comment?: string | null;
  rating: number;
  bookId: string;
  isVerifiedPurchase?: boolean;
  moderationStatus?: ModerationStatus;
  moderationReason?: string | null;
};

export type CreateFeedbackRequest = {
  bookId: string;
  firstName?: string | null;
  lastName?: string | null;
  comment?: string | null;
  rating: number;
};

export type ListFeedbacksQuery = {
  bookId: string;
  pageIndex?: number;
  pageSize?: number;
  orderBy?: string;
  isDescending?: boolean;
};

export type ListModerationQueueQuery = {
  status?: ModerationStatus;
  pageIndex?: number;
  pageSize?: number;
};

export type RejectFeedbackRequest = {
  id: string;
  bookId?: string;
  reason?: string;
};

export type ApproveFeedbackRequest = {
  id: string;
  bookId?: string;
};

export type FeedbackSummary = {
  summary: string;
  classification: "NoData" | "Bad" | "Good" | "TopRated";
  averageRating: number | null;
  reviewCount: number;
  evidence: string;
  confidence: string;
};
