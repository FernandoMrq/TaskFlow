import { BreakpointObserver } from '@angular/cdk/layout';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { finalize, map } from 'rxjs';
import type { TaskDto } from '../models/task.models';
import { TaskService } from '../task.service';

/** Data passed to {@link TaskFormDialogComponent} when opened from the tasks page. */
export type TaskFormDialogData =
  | { mode: 'create' }
  | { mode: 'edit'; task: TaskDto };

/**
 * Maps an API due date to a local calendar date at local noon for stable datepicker binding.
 *
 * @param iso ISO 8601 string from the API, or null/undefined when unset
 * @returns Local date at 12:00, or null when unset or invalid
 */
export function apiDueDateToPickerDate(iso: string | null | undefined): Date | null {
  if (!iso) {
    return null;
  }
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) {
    return null;
  }
  return new Date(d.getFullYear(), d.getMonth(), d.getDate(), 12, 0, 0, 0);
}

/**
 * Converts a Material datepicker value to an ISO string for the API (local midday anchor).
 *
 * @param value Selected calendar date or null when cleared
 * @returns ISO string or null
 */
export function pickerDateToApiIso(value: Date | null): string | null {
  if (!value) {
    return null;
  }
  return new Date(
    value.getFullYear(),
    value.getMonth(),
    value.getDate(),
    12,
    0,
    0,
    0,
  ).toISOString();
}

@Component({
  selector: 'app-task-form-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatDatepickerModule,
    MatIconModule,
    MatProgressSpinnerModule,
  ],
  providers: [provideNativeDateAdapter()],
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
  private readonly breakpoint = inject(BreakpointObserver);

  readonly submitting = signal(false);

  /** Full-screen calendar on narrow viewports for touch targets. */
  protected readonly datepickerTouchUi = toSignal(
    this.breakpoint.observe('(max-width: 599.98px)').pipe(map((r) => r.matches)),
    { initialValue: false },
  );

  readonly form = this.fb.group({
    title: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(200)]),
    description: this.fb.nonNullable.control('', [Validators.maxLength(2000)]),
    dueDate: this.fb.control<Date | null>(null),
  });

  constructor() {
    if (this.data.mode === 'edit') {
      const t = this.data.task;
      this.form.patchValue({
        title: t.title,
        description: t.description ?? '',
        dueDate: apiDueDateToPickerDate(t.dueDate),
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

  /**
   * Clears the optional due date; keeps the field keyboard- and screen-reader friendly.
   */
  clearDueDate(): void {
    this.form.controls.dueDate.setValue(null);
    this.form.controls.dueDate.markAsTouched();
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }
    const { title, description, dueDate } = this.form.getRawValue();
    const dueIso = pickerDateToApiIso(dueDate);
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
