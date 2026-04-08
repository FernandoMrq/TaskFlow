import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { finalize } from 'rxjs';
import type { TaskStatus } from '../models/task.models';
import { allowedNextStatuses } from '../task-status';
import { TaskService } from '../task.service';

/** Payload for {@link ChangeStatusDialogComponent} — identifies the task and current status. */
export interface ChangeStatusDialogData {
  taskId: string;
  title: string;
  currentStatus: TaskStatus;
}

@Component({
  selector: 'app-change-status-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './change-status-dialog.component.html',
  styleUrl: './change-status-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChangeStatusDialogComponent {
  private readonly fb = inject(FormBuilder);
  private readonly dialogRef = inject(MatDialogRef<ChangeStatusDialogComponent, boolean>);
  readonly data = inject<ChangeStatusDialogData>(MAT_DIALOG_DATA);
  private readonly tasks = inject(TaskService);
  private readonly snackBar = inject(MatSnackBar);

  readonly submitting = signal(false);

  readonly options = allowedNextStatuses(this.data.currentStatus);

  readonly form = this.fb.nonNullable.group({
    newStatus: [this.options[0] ?? ('Todo' as TaskStatus), [Validators.required]],
  });

  cancel(): void {
    this.dialogRef.close(false);
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }
    const newStatus = this.form.getRawValue().newStatus;
    this.submitting.set(true);
    this.tasks
      .changeStatus(this.data.taskId, { newStatus })
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe({
        next: () => {
          this.snackBar.open('Status updated', 'Dismiss', { duration: 4000, panelClass: 'success-snackbar' });
          this.dialogRef.close(true);
        },
        error: () => {},
      });
  }
}
