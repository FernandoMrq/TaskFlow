import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { finalize } from 'rxjs';
import { ChangeStatusDialogComponent } from '../../features/tasks/components/change-status-dialog.component';
import { ConfirmDeleteDialogComponent } from '../../features/tasks/components/confirm-delete-dialog.component';
import { TaskCardComponent } from '../../features/tasks/components/task-card.component';
import { TaskFormDialogComponent } from '../../features/tasks/components/task-form-dialog.component';
import { AuthService } from '../../auth/auth.service';
import type { TaskSummaryDto } from '../../features/tasks/models/task.models';
import { TaskService } from '../../features/tasks/task.service';

/**
 * Route entry for `/tasks`: loads lists, opens dialogs, and coordinates {@link TaskService} calls.
 * Presentation is delegated to child components (cards, dialogs) per Appendix A.13 (page vs. components).
 */
@Component({
  selector: 'app-tasks-page',
  imports: [
    MatCardModule,
    MatButtonModule,
    MatFormFieldModule,
    MatSelectModule,
    MatPaginatorModule,
    TaskCardComponent,
  ],
  templateUrl: './tasks-page.component.html',
  styleUrl: './tasks-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TasksPageComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly tasksApi = inject(TaskService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  readonly tasks = signal<TaskSummaryDto[]>([]);
  readonly loading = signal(false);
  readonly totalCount = signal(0);
  readonly pageIndex = signal(0);
  readonly pageSize = signal(20);
  readonly statusFilter = signal<string>('');

  /** Placeholder count for loading skeleton cards. */
  protected readonly skeletonSlots = [0, 1, 2, 3, 4, 5] as const;

  ngOnInit(): void {
    this.loadTasks();
  }

  protected onStatusFilter(value: string): void {
    this.statusFilter.set(value);
    this.pageIndex.set(0);
    this.loadTasks();
  }

  protected onPage(ev: PageEvent): void {
    this.pageIndex.set(ev.pageIndex);
    this.pageSize.set(ev.pageSize);
    this.loadTasks();
  }

  protected openCreate(): void {
    this.dialog
      .open(TaskFormDialogComponent, {
        width: 'min(100vw - 32px, 440px)',
        data: { mode: 'create' as const },
      })
      .afterClosed()
      .subscribe((ok) => {
        if (ok) {
          this.loadTasks();
        }
      });
  }

  protected onEdit(summary: TaskSummaryDto): void {
    this.tasksApi.getById(summary.id).subscribe({
      next: (task) => {
        this.dialog
          .open(TaskFormDialogComponent, {
            width: 'min(100vw - 32px, 440px)',
            data: { mode: 'edit' as const, task },
          })
          .afterClosed()
          .subscribe((ok) => {
            if (ok) {
              this.loadTasks();
            }
          });
      },
      error: () => {},
    });
  }

  protected onDelete(summary: TaskSummaryDto): void {
    this.dialog
      .open(ConfirmDeleteDialogComponent, {
        width: 'min(100vw - 32px, 400px)',
        data: { title: summary.title },
      })
      .afterClosed()
      .subscribe((confirmed) => {
        if (!confirmed) {
          return;
        }
        this.tasksApi.delete(summary.id).subscribe({
          next: () => {
            this.snackBar.open('Task deleted', 'Dismiss', {
              duration: 4000,
              panelClass: 'success-snackbar',
            });
            this.loadTasks();
          },
          error: () => {},
        });
      });
  }

  protected onChangeStatus(summary: TaskSummaryDto): void {
    this.dialog
      .open(ChangeStatusDialogComponent, {
        width: 'min(100vw - 32px, 400px)',
        data: {
          taskId: summary.id,
          title: summary.title,
          currentStatus: summary.status,
        },
      })
      .afterClosed()
      .subscribe((ok) => {
        if (ok) {
          this.loadTasks();
        }
      });
  }

  private loadTasks(): void {
    this.loading.set(true);
    const status = this.statusFilter();
    this.tasksApi
      .list({
        page: this.pageIndex() + 1,
        pageSize: this.pageSize(),
        status: status || undefined,
      })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (r) => {
          this.tasks.set(r.items);
          this.totalCount.set(r.totalCount);
          const lastIndex = r.totalCount === 0 ? 0 : Math.ceil(r.totalCount / r.pageSize) - 1;
          if (r.items.length === 0 && r.totalCount > 0 && this.pageIndex() > lastIndex) {
            this.pageIndex.set(lastIndex);
            this.loadTasks();
          }
        },
        error: () => {},
      });
  }
}
