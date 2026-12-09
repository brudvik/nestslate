import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { SourcesApi } from '../../core/sources/sources-api';
import { TopBar } from '../../shared/top-bar';
import { AdminTabs } from './admin-tabs';

/**
 * NestSlate Admin: sources. MET Norway's terms require every weather request to say who is behind it, and whoever runs
 * a NestSlate installation answers for its traffic, so the site administrator enters their own contact here. Weather
 * stays off until it is set.
 */
@Component({
  selector: 'ns-source-settings-page',
  imports: [FormsModule, TranslocoDirective, TopBar, AdminTabs],
  template: `
    <ns-top-bar />
    <main class="page" *transloco="let t">
      <h1>{{ t('admin.title') }}</h1>
      <ns-admin-tabs />
      <h2>{{ t('sourceSettings.title') }}</h2>
      <p class="lead">{{ t('sourceSettings.lead') }}</p>
      @if (loaded() && !saved()) {
        <p class="status">{{ t('sourceSettings.off') }}</p>
      }
      <form class="card" (ngSubmit)="save()">
        <label for="met-contact">{{ t('sourceSettings.contact') }}</label>
        <input id="met-contact" name="contact" maxlength="200" required [placeholder]="t('sourceSettings.placeholder')"
          [ngModel]="contact()" (ngModelChange)="contact.set($event)" />
        <small class="hint">{{ t('sourceSettings.hint') }}</small>
        <button class="ns-button" type="submit" [disabled]="busy() || !contact().trim()">{{ t('sourceSettings.save') }}</button>
      </form>
      @if (notice(); as key) {
        <p class="notice" role="status">{{ t(key) }}</p>
      }
      @if (error(); as key) {
        <p class="ns-error" role="alert">{{ t(key) }}</p>
      }
    </main>
  `,
  styles: `
    .page { max-width: 760px; margin: 0 auto; padding: clamp(24px, 4vw, 48px) max(5vw, 16px); display: flex; flex-direction: column; gap: 14px; }
    h1 { font-size: clamp(30px, 3.4vw, 40px); font-weight: 800; }
    .lead, .hint { margin: 0; color: var(--ns-muted); }
    .status { margin: 0; padding: 10px 12px; border-radius: var(--ns-radius-small); background: var(--ns-primary-soft); }
    .notice { margin: 0; color: var(--ns-success); font-weight: 600; }
    .card { display: flex; flex-direction: column; gap: 6px; padding: 22px; border: 1px solid var(--ns-line);
      border-radius: var(--ns-radius); background: var(--ns-surface); }
    .card .ns-button { align-self: flex-start; margin-top: 10px; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SourceSettingsPage implements OnInit {
  private readonly api = inject(SourcesApi);

  /** The contact being edited. */
  protected readonly contact = signal('');

  /** Whether a contact is saved on the server. */
  protected readonly saved = signal(false);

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
      const { metContact } = await this.api.settings();
      this.contact.set(metContact ?? '');
      this.saved.set(metContact !== null);
      this.loaded.set(true);
    });
  }

  /** Saves the contact; weather fetching starts within a minute. */
  protected save(): Promise<void> {
    return this.run(async () => {
      await this.api.saveSettings(this.contact().trim());
      this.saved.set(true);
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
