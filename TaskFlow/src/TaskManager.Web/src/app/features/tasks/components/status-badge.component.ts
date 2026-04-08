import { NgClass } from '@angular/common';
import { ChangeDetectionStrategy, Component, Input } from '@angular/core';

/** API / domain task status values (PascalCase), same as `TaskStatus` in task models. */
export type StatusBadgeTaskStatus = 'Todo' | 'InProgress' | 'Done';

/**
 * Pill-shaped status label with semantic colors (todo / in-progress / done / overdue)
 * aligned with `TaskFlow-Design-Spec.md` and the domain state machine.
 */
@Component({
  selector: 'app-status-badge',
  standalone: true,
  imports: [NgClass],
  template: `
    <span class="status-badge" [ngClass]="cssClass()">
      <span class="dot" aria-hidden="true"></span>
      {{ label() }}
    </span>
  `,
  styles: `
    .status-badge {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      padding: 0.25rem 0.625rem;
      border-radius: 999px;
      font-size: 0.6875rem;
      font-weight: 700;
      letter-spacing: 0.05em;
      text-transform: uppercase;
    }
    .dot {
      width: 6px;
      height: 6px;
      border-radius: 50%;
      background: currentColor;
    }
    .todo {
      background: var(--status-todo-bg);
      color: var(--status-todo-fg);
    }
    .inprogress {
      background: var(--status-progress-bg);
      color: var(--status-progress-fg);
    }
    .inprogress .dot {
      animation: status-pulse 2s ease-in-out infinite;
    }
    .done {
      background: var(--status-done-bg);
      color: var(--status-done-fg);
    }
    .overdue {
      background: var(--status-overdue-bg);
      color: var(--status-overdue-fg);
    }
    @keyframes status-pulse {
      0%,
      100% {
        opacity: 1;
      }
      50% {
        opacity: 0.6;
      }
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusBadgeComponent {
  /** Current task status from the API. */
  @Input({ required: true }) status!: StatusBadgeTaskStatus;

  /** When true and status is not Done, the badge shows Overdue styling. */
  @Input() isOverdue = false;

  protected cssClass(): string {
    if (this.isOverdue && this.status !== 'Done') {
      return 'overdue';
    }
    return this.status === 'InProgress' ? 'inprogress' : this.status.toLowerCase();
  }

  protected label(): string {
    if (this.isOverdue && this.status !== 'Done') {
      return 'Overdue';
    }
    if (this.status === 'InProgress') {
      return 'In progress';
    }
    return this.status;
  }
}
