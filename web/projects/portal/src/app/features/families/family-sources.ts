import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { statusKey } from 'widgets';
import { errorKey } from '../../core/http/api-error';
import { FamilySource, SourceKind, SourcesApi } from '../../core/sources/sources-api';

/**
 * The family's calendar and waste collection links (ICS). Everyone sees which exist and whether they work, so Studio
 * can use them; administrators add and remove them. A private calendar link is as good as a password, so after it is
 * saved only its host is ever shown.
 */
@Component({
  selector: 'ns-family-sources',
  imports: [DatePipe, FormsModule, TranslocoDirective],
  template: `
    <section class="card" *transloco="let t">
      <h2>{{ t('sources.title', { count: sources().length }) }}</h2>
      @if (loaded() && !sources().length) {
        <p class="muted">{{ t(isAdmin() ? 'sources.noneAdmin' : 'sources.none') }}</p>
      }
      <ul>
        @for (s of sources(); track s.id) {
          <li>
            <span class="who">
              <strong>{{ s.name }}</strong>
              <small>{{ t(s.kind === 'Waste' ? 'sources.waste' : 'sources.calendar') }} · {{ s.host }}</small>
              @if (s.error) {
                <small class="problem">{{ t(statusKey(s.error)) }}</small>
              } @else if (s.fetchedAtUtc) {
                <small>{{ t('sources.fetched', { date: (s.fetchedAtUtc | date: 'short') }) }}</small>
              } @else {
                <small>{{ t('sources.notFetched') }}</small>
              }
            </span>
            @if (isAdmin()) {
              <button class="ns-button secondary" type="button" [disabled]="busy()" (click)="remove(s)">{{ t('sources.delete') }}</button>
            }
          </li>
        }
      </ul>
      @if (isAdmin()) {
        <form (ngSubmit)="add()">
          <div class="row">
            <div>
              <label for="source-kind">{{ t('sources.kind') }}</label>
              <select id="source-kind" name="kind" [ngModel]="kind()" (ngModelChange)="kind.set($event)">
                <option value="Calendar">{{ t('sources.calendar') }}</option>
                <option value="Waste">{{ t('sources.waste') }}</option>
              </select>
            </div>
            <div class="grow">
              <label for="source-name">{{ t('sources.name') }}</label>
              <input id="source-name" name="name" maxlength="80" required [placeholder]="t(kind() === 'Waste' ? 'sources.wastePlaceholder' : 'sources.namePlaceholder')"
                [ngModel]="name()" (ngModelChange)="name.set($event)" />
            </div>
          </div>
          <label for="source-url">{{ t('sources.url') }}</label>
          <input id="source-url" name="url" type="url" required autocomplete="off" placeholder="https://…/calendar.ics"
            [ngModel]="url()" (ngModelChange)="url.set($event)" />
          <small class="muted">{{ t(kind() === 'Waste' ? 'sources.wasteHint' : 'sources.urlHint') }}</small>
          <button class="ns-button" type="submit" [disabled]="busy() || !name().trim() || !url().trim()">{{ t('sources.add') }}</button>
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
    .who { display: flex; flex-direction: column; min-width: 0; }
    small, .muted { color: var(--ns-muted); }
    .muted { margin: 0; }
    small.problem { color: var(--ns-danger); }
    form { display: flex; flex-direction: column; gap: 6px; }
    .row { display: flex; gap: 10px; flex-wrap: wrap; }
    .grow { flex: 1 1 180px; }
    form .ns-button { align-self: flex-start; margin-top: 6px; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilySources implements OnInit {
  private readonly api = inject(SourcesApi);

  /** The family. */
  readonly familyId = input.required<string>();

  /** Whether I administer the family. */
  readonly isAdmin = input(false);

  /** The sources. */
  protected readonly sources = signal<FamilySource[]>([]);

  /** Whether the list has loaded once. */
  protected readonly loaded = signal(false);

  /** Kind for a new source. */
  protected readonly kind = signal<SourceKind>('Calendar');

  /** Name for a new source. */
  protected readonly name = signal('');

  /** Link for a new source. */
  protected readonly url = signal('');

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** The translation key of a fetch error, for the template. */
  protected readonly statusKey = statusKey;

  /** Loads the sources. */
  ngOnInit(): Promise<void> {
    return this.run(() => this.load());
  }

  /** Adds a source and clears the form; the link is not kept in the page. */
  protected add(): Promise<void> {
    return this.run(async () => {
      await this.api.add(this.familyId(), this.kind(), this.name().trim(), this.url().trim());
      this.name.set('');
      this.url.set('');
      await this.load();
    });
  }

  /**
   * Removes a source.
   * @param source The source.
   */
  protected remove(source: FamilySource): Promise<void> {
    return this.run(async () => {
      await this.api.delete(this.familyId(), source.id);
      await this.load();
    });
  }

  private async load(): Promise<void> {
    this.sources.set(await this.api.list(this.familyId()));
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
