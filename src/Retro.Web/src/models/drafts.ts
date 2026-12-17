export interface FeedbackDraft {
  id: string;
  columnId: string;
  content: string;
  isAnonymous: boolean;
  isPrivate: boolean;
  createdAt: string;
  updatedAt?: string | null;
}

export interface SaveDraftRequest {
  content: string;
  columnId: string;
  isAnonymous: boolean;
  isPrivate: boolean;
}
