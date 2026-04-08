import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import type { TaskSummaryDto } from './models/task.models';
import { allowedNextStatuses, isClientOverdue, isDoneStatus } from './task-status';

@Component({
  selector: 'app-task-card',
  imports: [MatCardModule, MatButtonModule, DatePipe],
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
}
