import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { SourcesApi } from '../../core/sources/sources-api';
import { PageHeader } from '../../shared/page-header';

/**
 * NestSlate Admin: sources. MET Norway's terms require every weather request to say who is behind it, and whoever runs
 * a NestSlate installation answers for its traffic, so the site administrator enters their own contact here. Weather
 * stays off until it is set. Entur asks the same for public transport, with a client name.
 */
@Component({
  selector: 'ns-source-settings-page',
  imports: [FormsModule, TranslocoDirective, PageHeader],
  template: `
    <section class="ns-view" *transloco="let t">
      <ns-page-header [heading]="t('admin.sources')" [context]="t('admin.title')">
        @if (notice(); as key) {
          <span class="notice" role="status">{{ t(key) }}</span>
        }
        <button class="ns-button" type="submit" form="source-settings" [disabled]="busy()">{{ t('sourceSettings.save') }}</button>
      </ns-page-header>
      <div class="ns-view-body">
        @if (error(); as key) {
          <p class="ns-error" role="alert">{{ t(key) }}</p>
        }
        <form id="source-settings" class="panels" (ngSubmit)="save()">
          <section class="ns-panel">
            <header class="ns-panel-head">
              <h2>{{ t('sourceSettings.title') }}</h2>
              <span class="state" [class.on]="!!savedContact()">{{ t(savedContact() ? 'system.on' : 'system.off') }}</span>
            </header>
            <div class="ns-panel-body">
              <p class="ns-muted">{{ t('sourceSettings.lead') }}</p>
              <div>
                <label for="met-contact">{{ t('sourceSettings.contact') }}</label>
                <input id="met-contact" name="contact" maxlength="200" [placeholder]="t('sourceSettings.placeholder')"
                  [ngModel]="contact()" (ngModelChange)="contact.set($event)" />
              </div>
              <p class="ns-hint">{{ t('sourceSettings.hint') }}</p>
              @if (loaded() && !savedContact()) {
                <p class="status">{{ t('sourceSettings.off') }}</p>
              }
            </div>
          </section>
          <section class="ns-panel">
            <header class="ns-panel-head">
              <h2>{{ t('sourceSettings.enturTitle') }}</h2>
              <span class="state" [class.on]="!!savedClient()">{{ t(savedClient() ? 'system.on' : 'system.off') }}</span>
            </header>
            <div class="ns-panel-body">
              <p class="ns-muted">{{ t('sourceSettings.enturLead') }}</p>
              <div>
                <label for="entur-client">{{ t('sourceSettings.enturClient') }}</label>
                <input id="entur-client" name="client" maxlength="100" [placeholder]="t('sourceSettings.enturPlaceholder')"
                  [ngModel]="client()" (ngModelChange)="client.set($event)" />
              </div>
              <p class="ns-hint">{{ t('sourceSettings.enturHint') }}</p>
              @if (loaded() && !savedClient()) {
                <p class="status">{{ t('sourceSettings.enturOff') }}</p>
              }
            </div>
          </section>
          <section class="ns-panel">
            <header class="ns-panel-head">
              <h2>{{ t('sourceSettings.powerTitle') }}</h2>
              <span class="state on">{{ t('system.on') }}</span>
            </header>
            <div class="ns-panel-body">
              <p class="ns-muted">{{ t('sourceSettings.powerLead') }}</p>
            </div>
          </section>
        </form>
      </div>
    </section>
  `,
  styles: `
    :host { display: contents; }
    .panels { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 20px; align-items: start; }
    .status { margin: 0; padding: 10px 12px; border-radius: var(--ns-radius-small); background: var(--ns-primary-soft); font-size: 14px; }
    .notice { color: var(--ns-success); font-weight: 600; }
    .state { padding: 2px 10px; border-radius: 999px; background: var(--ns-primary-soft); color: var(--ns-muted); font-size: 13px; font-weight: 700; }
    .state.on { background: color-mix(in srgb, var(--ns-success) 14%, transparent); color: var(--ns-success); }
    @media (max-width: 1100px) { .panels { grid-template-columns: minmax(0, 1fr); } }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SourceSettingsPage implements OnInit {
  private readonly api = inject(SourcesApi);

  /** The contact being edited. */
  protected readonly contact = signal('');

  /** The Entur client name being edited. */
  protected readonly client = signal('');

  /** Whether a MET contact is saved on the server. */
  protected readonly savedContact = signal(false);

  /** Whether an Entur client name is saved on the server. */
  protected readonly savedClient = signal(false);

  /** Whether the settings have loaded. */
  protected readonly loaded = signal(false);

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last success message, or `null`. */
  protected readonly notice = signal<string | null>(null);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads the saved contact. */
  ngOnInit(): Promise<void> {
    return this.run(async () => {
      const { metContact, enturClientName } = await this.api.settings();
      this.contact.set(metContact ?? '');
      this.client.set(enturClientName ?? '');
      this.savedContact.set(metContact !== null);
      this.savedClient.set(enturClientName !== null);
      this.loaded.set(true);
    });
  }

  /** Saves both; an empty field turns that source off. Fetching starts within a minute. */
  protected save(): Promise<void> {
    return this.run(async () => {
      const metContact = this.contact().trim() || null;
      const enturClientName = this.client().trim() || null;
      await this.api.saveSettings({ metContact, enturClientName });
      this.savedContact.set(metContact !== null);
      this.savedClient.set(enturClientName !== null);
      this.notice.set('sourceSettings.saved');
    });
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await action();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
