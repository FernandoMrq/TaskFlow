import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-tasks-page',
  imports: [MatCardModule],
  template: `
    <div class="page">
      <mat-card>
        <mat-card-header>
          <mat-card-title>Tasks</mat-card-title>
          <mat-card-subtitle>
            Signed in as {{ auth.currentUser()?.email }} — full list comes in P-13.
          </mat-card-subtitle>
        </mat-card-header>
        <mat-card-content>
          <p>This placeholder confirms navigation after login.</p>
        </mat-card-content>
      </mat-card>
    </div>
  `,
  styles: `
    .page {
      padding: 1.5rem 1rem;
      max-width: 720px;
      margin: 0 auto;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TasksPageComponent {
  readonly auth = inject(AuthService);
}
