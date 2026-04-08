import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import type { TaskSummaryDto } from './models/task.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { allowedNextStatuses, isClientOverdue, isDoneStatus } from './task-status';

@Component({
  selector: 'app-task-card',
  imports: [MatCardModule, MatButtonModule, DatePipe, StatusBadgeComponent],
  templateUrl: './task-card.component.html',
  styleUrl: './task-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskCardComponent {
  readonly task = input.required<TaskSummaryDto>();

  readonly edit = output<void>();
  readonly delete = output<void>();
  readonly changeStatus = output<void>();

  protected canMutate(): boolean {
    return !isDoneStatus(this.task().status);
  }

  protected canChangeStatus(): boolean {
    return allowedNextStatuses(this.task().status).length > 0;
  }

  protected overdue(): boolean {
    return isClientOverdue(this.task());
  }

  /**
   * CSS suffix for the left accent bar and card surface (todo / inprogress / done / overdue).
   * Overdue overrides when due date is before today and status is not Done.
   */
  protected statusVariant(): 'todo' | 'inprogress' | 'done' | 'overdue' {
    const t = this.task();
    if (this.overdue()) {
      return 'overdue';
    }
    switch (t.status) {
      case 'Todo':
        return 'todo';
      case 'InProgress':
        return 'inprogress';
      case 'Done':
        return 'done';
      default:
        return 'todo';
    }
  }
}
