/** Matches API / domain task status strings (PascalCase). */
export type TaskStatus = 'Todo' | 'InProgress' | 'Done';

export interface TaskSummaryDto {
  id: string;
  title: string;
  status: TaskStatus;
  dueDate: string | null;
  isOverdue: boolean;
}

export interface TaskDto {
  id: string;
  title: string;
  description: string | null;
  status: TaskStatus;
  dueDate: string | null;
  userId: string;
  isOverdue: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface CreateTaskRequest {
  title: string;
  description?: string | null;
  dueDate?: string | null;
}

export interface UpdateTaskRequest {
  title: string;
  description?: string | null;
  dueDate?: string | null;
}

export interface ChangeTaskStatusRequest {
  newStatus: TaskStatus;
}

export interface ListTasksParams {
  status?: string;
  page: number;
  pageSize: number;
  sortBy?: string;
  sortDir?: 'asc' | 'desc';
}
