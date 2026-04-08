import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { finalize } from 'rxjs';
import type { TaskDto } from '../models/task.models';
import { TaskService } from '../task.service';

/** Data passed to {@link TaskFormDialogComponent} when opened from the tasks page. */
export type TaskFormDialogData =
  | { mode: 'create' }
  | { mode: 'edit'; task: TaskDto };

function toDateInputValue(iso: string | null | undefined): string {
  if (!iso) {
    return '';
  }
  const d = new Date(iso);
  const y = d.getFullYear();
  const m = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return `${y}-${m}-${day}`;
}

function fromDateInputValue(v: string): string | null {
  const t = v?.trim();
  if (!t) {
    return null;
  }
  return new Date(`${t}T12:00:00`).toISOString();
}

@Component({
  selector: 'app-task-form-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './task-form-dialog.component.html',
  styleUrl: './task-form-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskFormDialogComponent {
  private readonly fb = inject(FormBuilder);
  private readonly dialogRef = inject(MatDialogRef<TaskFormDialogComponent, boolean>);
  private readonly data = inject<TaskFormDialogData>(MAT_DIALOG_DATA);
  private readonly tasks = inject(TaskService);
  private readonly snackBar = inject(MatSnackBar);

  readonly submitting = signal(false);

  readonly form = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(500)]],
    description: [''],
    dueDate: [''],
  });

  constructor() {
    if (this.data.mode === 'edit') {
      const t = this.data.task;
      this.form.patchValue({
        title: t.title,
        description: t.description ?? '',
        dueDate: toDateInputValue(t.dueDate),
      });
    }
  }

  protected isEdit(): boolean {
    return this.data.mode === 'edit';
  }

  protected title(): string {
    return this.data.mode === 'edit' ? 'Edit task' : 'New task';
  }

  cancel(): void {
    this.dialogRef.close(false);
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }
    const { title, description, dueDate } = this.form.getRawValue();
    const dueIso = fromDateInputValue(dueDate);
    const payload = {
      title: title.trim(),
      description: description.trim() ? description.trim() : null,
      dueDate: dueIso,
    };

    this.submitting.set(true);

    if (this.data.mode === 'create') {
      this.tasks
        .create(payload)
        .pipe(finalize(() => this.submitting.set(false)))
        .subscribe({
          next: () => {
            this.snackBar.open('Task created', 'Dismiss', { duration: 4000, panelClass: 'success-snackbar' });
            this.dialogRef.close(true);
          },
          error: () => {},
        });
      return;
    }

    const id = this.data.task.id;
    this.tasks
      .update(id, payload)
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe({
        next: () => {
          this.snackBar.open('Task updated', 'Dismiss', { duration: 4000, panelClass: 'success-snackbar' });
          this.dialogRef.close(true);
        },
        error: () => {},
      });
  }
}
