export type ActionItemStatus = 'Open' | 'InProgress' | 'Completed';

export interface ActionItem {
  id: string;
  retrospectiveId: string;
  feedbackItemId?: string | null;
  description: string;
  assignedToParticipantId?: string | null;
  assignedToDisplayName?: string | null;
  dueDate?: string | null;
  status: ActionItemStatus;
  createdAt: string;
  updatedAt?: string | null;
}
