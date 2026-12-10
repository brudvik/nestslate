import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { BoardWidget } from 'widgets';
import { DashboardSummary, DashboardsApi } from '../../core/dashboards/dashboards-api';
import { errorKey } from '../../core/http/api-error';
import { Icon } from '../../shared/icon';
import { PageHeader } from '../../shared/page-header';
import { BoardPreview } from './board-preview';
import { FamilyContext } from './family-context';
import { LocalDatePipe } from '../../shared/local-date.pipe';

/**
 * A family's boards (`/families/:id/boards`) as cards with a miniature of each layout: open one in Studio, and for
 * administrators create one (from the header) or delete one.
 */
@Component({
  selector: 'ns-family-dashboards',
  imports: [LocalDatePipe, FormsModule, RouterLink, TranslocoDirective, Icon, PageHeader, BoardPreview],
  template: `
    <section class="ns-view" *transloco="let t">
      <ns-page-header [heading]="t('nav.boards')" [context]="context.name()">
        @if (context.isAdmin()) {
          <form class="create" (ngSubmit)="create()">
            <label for="board-name" class="ns-visually-hidden">{{ t('dashboards.newName') }}</label>
            <input id="board-name" name="name" maxlength="80" required [placeholder]="t('dashboards.newPlaceholder')"
              [ngModel]="name()" (ngModelChange)="name.set($event)" />
            <button class="ns-button" type="submit" [disabled]="busy() || !name().trim()"><ns-icon name="plus" />{{ t('dashboards.create') }}</button>
          </form>
        }
      </ns-page-header>
      <div class="ns-view-body">
        @if (error(); as key) {
          <p class="ns-error" role="alert">{{ t(key) }}</p>
        }
        @if (loaded() && !boards().length) {
          <p class="ns-empty">{{ t(context.isAdmin() ? 'dashboards.noneAdmin' : 'dashboards.none') }}</p>
        }
        <ul class="cards">
          @for (b of boards(); track b.id) {
            <li class="card">
              <a [routerLink]="['/families', context.id(), 'dashboards', b.id]" class="open" [attr.aria-label]="t('dashboards.open', { name: b.name })">
                <ns-board-preview [widgets]="layouts()[b.id] ?? []" />
              </a>
              <div class="meta">
                <span class="ns-row-text">
                  <strong>{{ b.name }}</strong>
                  <small>{{ t('dashboards.summary', { widgets: b.widgetCount, screens: b.deviceCount }) }}</small>
                  <small>{{ t('dashboards.updated', { date: (b.updatedAtUtc | localDate: 'short') }) }}</small>
                </span>
                <span class="ns-row-actions">
                  <a class="ns-button secondary small" [routerLink]="['/families', context.id(), 'dashboards', b.id]">
                    <ns-icon name="open" [size]="16" />{{ t(context.isAdmin() ? 'dashboards.edit' : 'dashboards.view') }}
                  </a>
                  @if (context.isAdmin()) {
                    <button class="ns-button ghost small" type="button" [disabled]="busy()" (click)="remove(b)"
                      [attr.aria-label]="t('dashboards.deleteNamed', { name: b.name })" [title]="t('dashboards.delete')">
                      <ns-icon name="trash" [size]="16" />
                    </button>
                  }
                </span>
              </div>
            </li>
          }
        </ul>
      </div>
    </section>
  `,
  styles: `
    :host { display: contents; }
    .create { display: flex; gap: 8px; }
    .create input { width: 240px; }
    .cards { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fill, minmax(340px, 1fr)); gap: 20px; }
    .card { display: flex; flex-direction: column; gap: 12px; padding: 12px; border: 1px solid var(--ns-line);
      border-radius: var(--ns-radius); background: var(--ns-surface); }
    .open { display: block; border-radius: var(--ns-radius-small); }
    .open:hover ns-board-preview { opacity: 0.85; }
    .meta { display: flex; justify-content: space-between; align-items: flex-end; gap: 10px; padding: 0 4px 2px; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyDashboards implements OnInit {
  private readonly api = inject(DashboardsApi);
  private readonly router = inject(Router);

  /** The family, read by the template. */
  protected readonly context = inject(FamilyContext);

  /** The boards. */
  protected readonly boards = signal<DashboardSummary[]>([]);

  /** Each board's widgets, for the miniatures; filled in after the list. */
  protected readonly layouts = signal<Partial<Record<string, BoardWidget[]>>>({});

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
      const { id } = await this.api.create(this.context.id(), this.name().trim());
      await this.router.navigate(['/families', this.context.id(), 'dashboards', id]);
    });
  }

  /**
   * Deletes a board.
   * @param board The board.
   */
  protected remove(board: DashboardSummary): Promise<void> {
    return this.run(async () => {
      await this.api.delete(this.context.id(), board.id);
      await this.load();
    });
  }

  private async load(): Promise<void> {
    const family = this.context.id();
    const boards = await this.api.list(family);
    this.boards.set(boards);
    this.loaded.set(true);
    // The miniatures are a nicety: a board that fails to load just shows an empty one.
    const details = await Promise.all(boards.map((b) => this.api.get(family, b.id).catch(() => null)));
    this.layouts.set(Object.fromEntries(boards.map((b, i) => [b.id, details[i]?.widgets ?? []])));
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
