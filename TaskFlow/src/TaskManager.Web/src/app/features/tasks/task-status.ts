import type { TaskStatus } from './models/task.models';

/** Allowed status transitions (UI + domain). Done is terminal. */
export const ALLOWED_STATUS_TRANSITIONS: Readonly<Record<TaskStatus, readonly TaskStatus[]>> = {
  Todo: ['InProgress'],
  InProgress: ['Todo', 'Done'],
  Done: [],
};

export function allowedNextStatuses(current: TaskStatus): readonly TaskStatus[] {
  return ALLOWED_STATUS_TRANSITIONS[current];
}

export function isDoneStatus(status: TaskStatus): boolean {
  return status === 'Done';
}

/** Date-only comparison in local calendar; overdue if due before today and not Done. */
export function isClientOverdue(task: { dueDate: string | null; status: TaskStatus }): boolean {
  if (task.status === 'Done' || !task.dueDate) {
    return false;
  }
  const due = new Date(task.dueDate);
  const today = new Date();
  const dueDay = new Date(due.getFullYear(), due.getMonth(), due.getDate()).getTime();
  const todayDay = new Date(today.getFullYear(), today.getMonth(), today.getDate()).getTime();
  return dueDay < todayDay;
}
