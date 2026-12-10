import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { SMART_HOME_PROVIDERS, SmartHomeApi, SmartHomeConnection, SmartHomeProvider } from '../../core/smart-home/smart-home-api';
import { PageHeader } from '../../shared/page-header';
import { LocalDatePipe } from '../../shared/local-date.pipe';
import { FamilyContext } from './family-context';
import { HomeyAccountForm } from './homey-account-form';

/** What the form holds for one system. */
interface Draft {
  /** Where it answers. */
  url: string;
  /** A new key; empty keeps the saved one. */
  token: string;
}

/**
 * The family's connections to Homey and Home Assistant. Members see which systems are connected; administrators
 * connect them. The key is sent once and never shown again, like a password: changing only the address keeps it.
 * Which screens may switch things is chosen per screen under Screens. The key field is masked text rather than a
 * password field, so the browser never fills in the member's own sign-in there.
 */
@Component({
  selector: 'ns-family-smart-home',
  imports: [FormsModule, TranslocoDirective, PageHeader, LocalDatePipe, HomeyAccountForm],
  template: `
    <section class="ns-view" *transloco="let t">
      <ns-page-header [heading]="t('nav.smartHome')" [context]="context.name()" />
      <div class="ns-view-body">
        <div class="systems">
          @for (p of providers; track p) {
            @let c = connection(p);
            <section class="ns-panel">
              <header class="ns-panel-head"><h2>{{ t('smartHome.' + p + '.name') }}</h2></header>
              <div class="ns-panel-body ns-form">
                @if (c) {
                  <p class="ok">{{ t('smartHome.connected', { url: c.baseUrl, date: (c.updatedAtUtc | localDate: 'short') }) }}</p>
                } @else if (loaded()) {
                  <p class="ns-hint">{{ t('smartHome.notConnected') }}</p>
                }
                @if (context.isAdmin() && p === 'Homey') {
                  <div>
                    <label for="homey-mode">{{ t('smartHome.account.mode') }}</label>
                    <select id="homey-mode" [ngModel]="homeyMode()" (ngModelChange)="homeyMode.set($event)">
                      <option value="key">{{ t('smartHome.account.modeKey') }}</option>
                      <option value="account">{{ t('smartHome.account.modeAccount') }}</option>
                    </select>
                  </div>
                }
                @if (context.isAdmin() && p === 'Homey' && homeyMode() === 'account') {
                  <ns-homey-account-form [familyId]="context.id()" [baseUrl]="c?.baseUrl ?? ''" />
                  @if (c) {
                    <button class="ns-button ghost" type="button" [disabled]="busy()" (click)="remove(p)">{{ t('smartHome.remove') }}</button>
                  }
                } @else if (context.isAdmin()) {
                  <form class="ns-form" (ngSubmit)="save(p)">
                    <div>
                      <label [for]="p + '-url'">{{ t('smartHome.url') }}</label>
                      <input [id]="p + '-url'" name="url" type="url" required autocomplete="off" data-1p-ignore data-lpignore="true" maxlength="200"
                        [placeholder]="t('smartHome.' + p + '.urlPlaceholder')" [ngModel]="draft(p).url" (ngModelChange)="edit(p, { url: $event })" />
                    </div>
                    <div>
                      <label [for]="p + '-token'">{{ t('smartHome.' + p + '.token') }}</label>
                      <input [id]="p + '-token'" name="token" type="text" class="secret" autocomplete="off" spellcheck="false" data-1p-ignore data-lpignore="true" [required]="!c"
                        [placeholder]="c ? t('smartHome.tokenKept') : ''" [ngModel]="draft(p).token" (ngModelChange)="edit(p, { token: $event })" />
                    </div>
                    <p class="ns-hint">{{ t('smartHome.' + p + '.hint') }}</p>
                    <div class="actions">
                      <button class="ns-button" type="submit" [disabled]="busy() || !ready(p)">{{ t(c ? 'smartHome.update' : 'smartHome.connect') }}</button>
                      @if (c) {
                        <button class="ns-button ghost" type="button" [disabled]="busy()" (click)="remove(p)">{{ t('smartHome.remove') }}</button>
                      }
                    </div>
                  </form>
                }
                @if (errorFor() === p && error(); as key) {
                  <p class="ns-error" role="alert">{{ t(key) }}</p>
                }
              </div>
            </section>
          }
        </div>
        <p class="ns-hint footnote">{{ t('smartHome.screensHint') }}</p>
      </div>
    </section>
  `,
  styles: `
    :host { display: contents; }
    .systems { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 22rem), 1fr)); gap: 1rem; align-items: start; }
    /* Masked without being a password field, so browsers neither fill in the member's own password nor offer to save the key. */
    .secret { -webkit-text-security: disc; }
    .ok { margin: 0; font-weight: 600; overflow-wrap: anywhere; }
    .actions { display: flex; gap: 0.5rem; flex-wrap: wrap; }
    .footnote { margin-top: 1rem; }
    .ns-button.ghost { align-self: flex-start; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilySmartHome implements OnInit {
  private readonly api = inject(SmartHomeApi);

  /** The family, read by the template. */
  protected readonly context = inject(FamilyContext);

  /** Both systems. */
  protected readonly providers = SMART_HOME_PROVIDERS;

  /** The saved connections. */
  protected readonly connections = signal<SmartHomeConnection[]>([]);

  /** Whether the list has loaded once. */
  protected readonly loaded = signal(false);

  /** What each form holds. */
  private readonly drafts = signal<Record<string, Draft>>({});

  /** How the Homey is connected: a local API key (Homey Pro 2023) or an Athom account (any Homey). */
  protected readonly homeyMode = signal<'key' | 'account'>('key');

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Which system the error belongs to. */
  protected readonly errorFor = signal<SmartHomeProvider | null>(null);

  private readonly byProvider = computed(() => new Map(this.connections().map((c) => [c.provider, c])));

  /** Loads the connections. */
  async ngOnInit(): Promise<void> {
    try {
      await this.load();
    } catch (e) {
      this.error.set(errorKey(e));
    }
  }

  /**
   * A system's saved connection.
   * @param p The system.
   * @returns The connection, if any.
   */
  protected connection(p: SmartHomeProvider): SmartHomeConnection | undefined {
    return this.byProvider().get(p);
  }

  /**
   * What a system's form holds.
   * @param p The system.
   * @returns The draft.
   */
  protected draft(p: SmartHomeProvider): Draft {
    return this.drafts()[p] ?? { url: this.connection(p)?.baseUrl ?? '', token: '' };
  }

  /**
   * Changes a system's form.
   * @param p The system.
   * @param change What changed.
   */
  protected edit(p: SmartHomeProvider, change: Partial<Draft>): void {
    this.drafts.update((d) => ({ ...d, [p]: { ...this.draft(p), ...change } }));
  }

  /**
   * Whether a system's form can be sent.
   * @param p The system.
   * @returns Whether it can.
   */
  protected ready(p: SmartHomeProvider): boolean {
    const d = this.draft(p);
    return !!d.url.trim() && (!!d.token.trim() || !!this.connection(p));
  }

  /**
   * Connects a system; the key leaves the page once sent.
   * @param p The system.
   */
  protected save(p: SmartHomeProvider): Promise<void> {
    const d = this.draft(p);
    return this.run(p, async () => {
      await this.api.configure(this.context.id(), p, d.url.trim(), d.token.trim() || null);
      this.drafts.update((all) => { const next = { ...all }; delete next[p]; return next; });
      await this.load();
    });
  }

  /**
   * Removes a system's connection.
   * @param p The system.
   */
  protected remove(p: SmartHomeProvider): Promise<void> {
    return this.run(p, async () => {
      await this.api.remove(this.context.id(), p);
      this.drafts.update((all) => { const next = { ...all }; delete next[p]; return next; });
      await this.load();
    });
  }

  private async load(): Promise<void> {
    this.connections.set(await this.api.list(this.context.id()));
    this.loaded.set(true);
  }

  private async run(p: SmartHomeProvider, action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    this.errorFor.set(p);
    try {
      await action();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
