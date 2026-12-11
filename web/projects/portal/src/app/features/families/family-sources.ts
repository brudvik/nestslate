import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { statusKey } from 'widgets';
import { errorKey } from '../../core/http/api-error';
import { Address, FamilySource, SourcesApi } from '../../core/sources/sources-api';
import { PageHeader } from '../../shared/page-header';
import { FamilyContext } from './family-context';
import { LocalDatePipe } from '../../shared/local-date.pipe';
import { WasteAddress } from './waste-address';

/** What the add form makes: an ICS calendar, an ICS waste calendar, a news feed, or a Min Renovasjon address. */
type AddKind = 'Calendar' | 'Waste' | 'Feed' | 'MinRenovasjon';

/** The host of Min Renovasjon sources, shown by name instead. */
const MIN_RENOVASJON_HOST = 'komteksky.norkart.no';

/**
 * The family's calendar and waste collection links (ICS), and Min Renovasjon addresses when the site administrator
 * has entered a key. Everyone sees which exist and whether they work, so Studio
 * can use them; administrators add and remove them. A private calendar link is as good as a password, so after it is
 * saved only its host is ever shown.
 */
@Component({
  selector: 'ns-family-sources',
  imports: [LocalDatePipe, FormsModule, TranslocoDirective, PageHeader, WasteAddress],
  template: `
    <section class="ns-view" *transloco="let t">
      <ns-page-header [heading]="t('nav.sources')" [context]="context.name()" />
      <div class="ns-view-body">
        <div class="fill" [class.ns-split]="context.isAdmin()">
          <section class="ns-panel">
            <header class="ns-panel-head"><h2>{{ t('sources.title', { count: sources().length }) }}</h2></header>
            <div class="list">
              @if (loaded() && !sources().length) {
                <p class="ns-empty">{{ t(context.isAdmin() ? 'sources.noneAdmin' : 'sources.none') }}</p>
              }
              <ul class="ns-rows">
                @for (s of sources(); track s.id) {
                  <li>
                    <span class="ns-row-text">
                      <strong>{{ s.name }}</strong>
                      <small>{{ t(kindKey(s.kind)) }} · {{ s.host === minRenovasjonHost ? 'Min Renovasjon' : s.host }}</small>
                      @if (s.error) {
                        <small class="problem">{{ t(statusKey(s.error)) }}</small>
                      } @else if (s.fetchedAtUtc) {
                        <small>{{ t('sources.fetched', { date: (s.fetchedAtUtc | localDate: 'short') }) }}</small>
                      } @else {
                        <small>{{ t('sources.notFetched') }}</small>
                      }
                    </span>
                    @if (context.isAdmin()) {
                      <button class="ns-button ghost small" type="button" [disabled]="busy()" (click)="remove(s)">{{ t('sources.delete') }}</button>
                    }
                  </li>
                }
              </ul>
            </div>
          </section>
          @if (context.isAdmin()) {
            <section class="ns-panel">
              <header class="ns-panel-head"><h2>{{ t('sources.addTitle') }}</h2></header>
              <form class="ns-panel-body ns-form" (ngSubmit)="add()">
                <div>
                  <label for="source-kind">{{ t('sources.kind') }}</label>
                  <select id="source-kind" name="kind" [ngModel]="kind()" (ngModelChange)="kind.set($event)">
                    <option value="Calendar">{{ t('sources.calendar') }}</option>
                    <option value="Waste">{{ t('sources.waste') }}</option>
                    <option value="Feed">{{ t('sources.feed') }}</option>
                    @if (wasteEnabled()) { <option value="MinRenovasjon">{{ t('sources.minRenovasjon') }}</option> }
                  </select>
                </div>
                <div>
                  <label for="source-name">{{ t('sources.name') }}</label>
                  <input id="source-name" name="name" maxlength="80" required [placeholder]="t(kind() === 'Calendar' ? 'sources.namePlaceholder' : kind() === 'Feed' ? 'sources.feedPlaceholder' : 'sources.wastePlaceholder')"
                    [ngModel]="name()" (ngModelChange)="name.set($event)" />
                </div>
                @if (kind() === 'MinRenovasjon') {
                  <ns-waste-address (chosen)="address.set($event)" />
                  <p class="ns-hint">{{ t('sources.minRenovasjonHint') }}</p>
                } @else {
                  <div>
                    <label for="source-url">{{ t('sources.url') }}</label>
                    <input id="source-url" name="url" type="url" required autocomplete="off" [placeholder]="kind() === 'Feed' ? 'https://…/rss' : 'https://…/calendar.ics'"
                      [ngModel]="url()" (ngModelChange)="url.set($event)" />
                  </div>
                  <p class="ns-hint">{{ t(kind() === 'Waste' ? 'sources.wasteHint' : kind() === 'Feed' ? 'sources.feedHint' : 'sources.urlHint') }}</p>
                }
                <button class="ns-button" type="submit" [disabled]="busy() || !ready()">{{ t('sources.add') }}</button>
                @if (error(); as key) {
                  <p class="ns-error" role="alert">{{ t(key) }}</p>
                }
              </form>
            </section>
          } @else if (error(); as key) {
            <p class="ns-error" role="alert">{{ t(key) }}</p>
          }
        </div>
      </div>
    </section>
  `,
  styles: `
    :host { display: contents; }
    .fill { height: 100%; }
    .fill:not(.ns-split) { display: flex; flex-direction: column; }
    .list { flex: 1; min-height: 0; overflow-y: auto; }
    small.problem { color: var(--ns-danger); }
    form .ns-button { align-self: flex-start; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilySources implements OnInit {
  private readonly api = inject(SourcesApi);

  /** The family, read by the template. */
  protected readonly context = inject(FamilyContext);

  /** The sources. */
  protected readonly sources = signal<FamilySource[]>([]);

  /** Whether the list has loaded once. */
  protected readonly loaded = signal(false);

  /** Kind for a new source. */
  protected readonly kind = signal<AddKind>('Calendar');

  /** Name for a new source. */
  protected readonly name = signal('');

  /** Link for a new source. */
  protected readonly url = signal('');

  /** The chosen Min Renovasjon address. */
  protected readonly address = signal<Address | null>(null);

  /** Whether the site administrator has entered a Min Renovasjon key. */
  protected readonly wasteEnabled = signal(false);

  /** Whether the form has what the chosen kind needs. */
  protected readonly ready = computed(() =>
    !!this.name().trim() && (this.kind() === 'MinRenovasjon' ? !!this.address() : !!this.url().trim()));

  /** Shown by name in the list. */
  protected readonly minRenovasjonHost = MIN_RENOVASJON_HOST;

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** The translation key of a fetch error, for the template. */
  protected readonly statusKey = statusKey;

  /**
   * The translation key naming a source's kind.
   * @param kind The kind.
   * @returns The key.
   */
  protected kindKey(kind: FamilySource['kind']): string {
    return kind === 'Waste' ? 'sources.waste' : kind === 'Feed' ? 'sources.feed' : 'sources.calendar';
  }

  /** Loads the sources. */
  ngOnInit(): Promise<void> {
    return this.run(async () => {
      await this.load();
      if (this.context.isAdmin()) this.wasteEnabled.set((await this.api.status()).wasteEnabled);
    });
  }

  /** Adds a source and clears the form; the link is not kept in the page. */
  protected add(): Promise<void> {
    return this.run(async () => {
      const kind = this.kind();
      const address = this.address();
      if (kind === 'MinRenovasjon' && address) await this.api.addWasteAddress(this.context.id(), this.name().trim(), address);
      else if (kind !== 'MinRenovasjon') await this.api.add(this.context.id(), kind, this.name().trim(), this.url().trim());
      this.name.set('');
      this.url.set('');
      this.address.set(null);
      await this.load();
    });
  }

  /**
   * Removes a source.
   * @param source The source.
   */
  protected remove(source: FamilySource): Promise<void> {
    return this.run(async () => {
      await this.api.delete(this.context.id(), source.id);
      await this.load();
    });
  }

  private async load(): Promise<void> {
    this.sources.set(await this.api.list(this.context.id()));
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
