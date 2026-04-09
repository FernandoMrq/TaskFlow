import { TestBed } from '@angular/core/testing';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { provideAnimations } from '@angular/platform-browser/animations';
import { of } from 'rxjs';
import type { TaskDto } from '../models/task.models';
import { TaskService } from '../task.service';
import {
  apiDueDateToPickerDate,
  pickerDateToApiIso,
  TaskFormDialogComponent,
} from './task-form-dialog.component';

const mockTaskDto: TaskDto = {
  id: 'task-1',
  title: 'Sample',
  description: null,
  status: 'Todo',
  dueDate: null,
  userId: 'user-1',
  isOverdue: false,
  createdAt: new Date().toISOString(),
  updatedAt: new Date().toISOString(),
};

describe('task form date helpers', () => {
  it('apiDueDateToPickerDate returns null when unset or invalid', () => {
    expect(apiDueDateToPickerDate(null)).toBeNull();
    expect(apiDueDateToPickerDate(undefined)).toBeNull();
    expect(apiDueDateToPickerDate('')).toBeNull();
    expect(apiDueDateToPickerDate('not-a-date')).toBeNull();
  });

  it('pickerDateToApiIso returns null when cleared', () => {
    expect(pickerDateToApiIso(null)).toBeNull();
  });

  it('pickerDateToApiIso and apiDueDateToPickerDate round-trip a local calendar day', () => {
    const localNoon = new Date(2026, 0, 15, 12, 0, 0, 0);
    const iso = pickerDateToApiIso(localNoon);
    expect(iso).toBeTruthy();
    const back = apiDueDateToPickerDate(iso);
    expect(back).not.toBeNull();
    expect(back!.getFullYear()).toBe(2026);
    expect(back!.getMonth()).toBe(0);
    expect(back!.getDate()).toBe(15);
    expect(back!.getHours()).toBe(12);
  });
});

describe('TaskFormDialogComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskFormDialogComponent],
      providers: [
        provideAnimations(),
        provideNativeDateAdapter(),
        { provide: MatDialogRef, useValue: { close: vi.fn() } },
        { provide: MAT_DIALOG_DATA, useValue: { mode: 'create' as const } },
        {
          provide: TaskService,
          useValue: {
            create: vi.fn(() => of(mockTaskDto)),
            update: vi.fn(() => of(mockTaskDto)),
          },
        },
      ],
    }).compileComponents();
  });

  it('should create with null due date in create mode', () => {
    const fixture = TestBed.createComponent(TaskFormDialogComponent);
    expect(fixture.componentInstance).toBeTruthy();
    expect(fixture.componentInstance.form.controls.dueDate.value).toBeNull();
  });
});
