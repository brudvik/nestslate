import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { DashboardSummary, DashboardsApi } from '../../core/dashboards/dashboards-api';
import { errorKey } from '../../core/http/api-error';

/** The family's boards: open one in Studio, and for administrators create or delete. */
@Component({
  selector: 'ns-family-dashboards',
  imports: [DatePipe, FormsModule, RouterLink, TranslocoDirective],
  template: `
    <section class="card" *transloco="let t">
      <h2>{{ t('dashboards.title', { count: boards().length }) }}</h2>
      @if (loaded() && !boards().length) {
        <p class="muted">{{ t(isAdmin() ? 'dashboards.noneAdmin' : 'dashboards.none') }}</p>
      }
      <ul>
        @for (b of boards(); track b.id) {
          <li>
            <a [routerLink]="['/families', familyId(), 'dashboards', b.id]" class="who">
              <strong>{{ b.name }}</strong>
              <small>{{ t('dashboards.summary', { widgets: b.widgetCount, screens: b.deviceCount }) }} ·
                {{ t('dashboards.updated', { date: (b.updatedAtUtc | date: 'short') }) }}</small>
            </a>
            @if (isAdmin()) {
              <button class="ns-button secondary" type="button" [disabled]="busy()" (click)="remove(b)">{{ t('dashboards.delete') }}</button>
            }
          </li>
        }
      </ul>
      @if (isAdmin()) {
        <form class="create" (ngSubmit)="create()">
          <div>
            <label for="board-name">{{ t('dashboards.newName') }}</label>
            <input id="board-name" name="name" maxlength="80" required [placeholder]="t('dashboards.newPlaceholder')"
              [ngModel]="name()" (ngModelChange)="name.set($event)" />
          </div>
          <button class="ns-button" type="submit" [disabled]="busy() || !name().trim()">{{ t('dashboards.create') }}</button>
        </form>
      }
      @if (error(); as key) {
        <p class="ns-error" role="alert">{{ t(key) }}</p>
      }
    </section>
  `,
  styles: `
    .card { display: flex; flex-direction: column; gap: 12px; padding: 22px; border: 1px solid var(--ns-line);
      border-radius: var(--ns-radius); background: var(--ns-surface); }
    h2 { font-size: 20px; }
    ul { list-style: none; margin: 0; padding: 0; }
    li { display: flex; justify-content: space-between; align-items: center; gap: 12px; padding: 10px 0; border-bottom: 1px solid var(--ns-line); }
    .who { display: flex; flex-direction: column; color: inherit; text-decoration: none; }
    small, .muted { color: var(--ns-muted); }
    .muted { margin: 0; }
    .create { display: flex; align-items: flex-end; gap: 10px; flex-wrap: wrap; }
    .create > div { flex: 1 1 200px; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyDashboards implements OnInit {
  private readonly api = inject(DashboardsApi);
  private readonly router = inject(Router);

  /** The family. */
  readonly familyId = input.required<string>();

  /** Whether I administer the family. */
  readonly isAdmin = input(false);

  /** The boards. */
  protected readonly boards = signal<DashboardSummary[]>([]);

  /** Whether the list has loaded once. */
  protected readonly loaded = signal(false);

  /** Name for a new board. */
  protected readonly name = signal('');

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads the boards. */
  ngOnInit(): Promise<void> {
    return this.run(() => this.load());
  }

  /** Creates a board and opens it in Studio. */
  protected create(): Promise<void> {
    return this.run(async () => {
      const { id } = await this.api.create(this.familyId(), this.name().trim());
      await this.router.navigate(['/families', this.familyId(), 'dashboards', id]);
    });
  }

  /**
   * Deletes a board.
   * @param board The board.
   */
  protected remove(board: DashboardSummary): Promise<void> {
    return this.run(async () => {
      await this.api.delete(this.familyId(), board.id);
      await this.load();
    });
  }

  private async load(): Promise<void> {
    this.boards.set(await this.api.list(this.familyId()));
    this.loaded.set(true);
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await action();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
