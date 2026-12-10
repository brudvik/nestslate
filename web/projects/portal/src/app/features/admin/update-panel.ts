import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { UPDATE_RUNNING, UpdateView, UpdatesApi } from '../../core/admin/updates-api';
import { errorKey } from '../../core/http/api-error';
import { LocalDatePipe } from '../../shared/local-date.pipe';

/** How often to ask while the updater is busy. */
const POLL_MS = 4000;

/**
 * NestSlate Admin › Overview › Updates: the running and the latest release, and a button to install it. Installing
 * asks twice, because NestSlate is offline for a minute while it happens; the page then follows the updater until it is
 * done and reloads, so the site administrator sees the new version.
 */
@Component({
  selector: 'ns-update-panel',
  imports: [TranslocoDirective, LocalDatePipe],
  template: `
    <section class="ns-panel" *transloco="let t">
      <header class="ns-panel-head"><h2>{{ t('update.title') }}</h2></header>
      <div class="ns-panel-body body">
        @if (view(); as v) {
          <dl>
            <dt>{{ t('update.running') }}</dt><dd>{{ v.running }}</dd>
            <dt>{{ t('update.latest') }}</dt>
            <dd [class.ok]="v.latest && !v.available">
              @if (v.latest) {
                @if (v.notesUrl) { <a [href]="v.notesUrl" target="_blank" rel="noopener">{{ v.latest }}</a> } @else { {{ v.latest }} }
              } @else { {{ t('update.unknown') }} }
            </dd>
            <dt>{{ t('update.checked') }}</dt>
            <dd>{{ v.checkedAtUtc ? (v.checkedAtUtc | localDate: 'short') : t('update.never') }}</dd>
            <dt>{{ t('update.state') }}</dt><dd>{{ t('update.phase.' + v.phase) }}</dd>
          </dl>
          @if (!v.updaterRunning) {
            <p class="hint">{{ t('update.noUpdater') }}</p>
          } @else {
            @if (v.error) { <p class="ns-error" role="alert">{{ t('errors.' + v.error) }}</p> }
            <div class="actions">
              <button class="ns-button secondary" type="button" [disabled]="busy() || running()" (click)="check()">
                {{ t('update.check') }}
              </button>
              @if (v.available && v.latest) {
                @if (confirming()) {
                  <button class="ns-button" type="button" [disabled]="busy() || running()" (click)="install(v.latest)">
                    {{ t('update.confirm', { version: v.latest }) }}
                  </button>
                } @else {
                  <button class="ns-button" type="button" [disabled]="busy() || running()" (click)="confirming.set(true)">
                    {{ t('update.install', { version: v.latest }) }}
                  </button>
                }
              }
            </div>
            @if (confirming()) { <p class="hint">{{ t('update.confirmHint') }}</p> }
          }
        }
        @if (error(); as key) { <p class="ns-error" role="alert">{{ t(key) }}</p> }
      </div>
    </section>
  `,
  styles: `
    :host { display: contents; }
    h2 { font-size: 16px; }
    .body { display: flex; flex-direction: column; gap: 12px; }
    dl { display: grid; grid-template-columns: auto 1fr; gap: 8px 16px; margin: 0; }
    dt { color: var(--ns-muted); }
    dd { margin: 0; overflow-wrap: anywhere; }
    dd.ok { color: var(--ns-success); font-weight: 600; }
    .actions { display: flex; gap: 10px; flex-wrap: wrap; }
    .hint { margin: 0; font-size: 14px; color: var(--ns-muted); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UpdatePanel implements OnInit {
  private readonly api = inject(UpdatesApi);
  private timer: ReturnType<typeof setTimeout> | undefined;

  /** What the updater last reported; `null` while loading. */
  protected readonly view = signal<UpdateView | null>(null);

  /** Whether a request is on its way. */
  protected readonly busy = signal(false);

  /** Whether the install button has been pressed once. */
  protected readonly confirming = signal(false);

  /** Translation key of the last request's error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Whether the updater is in the middle of something. */
  protected readonly running = computed(() => UPDATE_RUNNING.includes(this.view()?.phase ?? 'Idle'));

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  /** Loads the status. */
  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  /** Asks the updater to look for a release now, then follows it. */
  protected check(): Promise<void> {
    return this.request(() => this.api.check());
  }

  /** Asks the updater to install the latest release, then follows it. */
  protected install(version: string): Promise<void> {
    this.confirming.set(false);
    return this.request(() => this.api.install(version));
  }

  private async request(send: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await send();
      this.follow(Date.now());
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }

  /** Asks again until the updater has taken the request and finished; NestSlate may be offline meanwhile. */
  private follow(since: number): void {
    this.timer = setTimeout(async () => {
      const before = this.view()?.running;
      const ok = await this.refresh();
      const now = this.view();
      if (ok && now && before && now.running !== before) {
        location.reload(); // A new version runs: load its portal.
        return;
      }
      const waiting = Date.now() - since < 90_000; // The updater looks for requests every 30 s.
      if (!ok || this.running() || waiting) this.follow(since);
    }, POLL_MS);
  }

  private async refresh(): Promise<boolean> {
    try {
      this.view.set(await this.api.status());
      return true;
    } catch {
      return false; // Offline while the files are replaced.
    }
  }
}
