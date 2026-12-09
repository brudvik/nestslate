import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { AuthApi, EmailSettings } from '../../core/auth/auth-api';
import { SessionService } from '../../core/auth/session.service';
import { errorKey } from '../../core/http/api-error';
import { TopBar } from '../../shared/top-bar';

/** Empty settings for a platform without an e-mail server. */
const EMPTY: EmailSettings = { host: '', port: 587, security: 'StartTls', userName: '', fromAddress: '', fromName: 'NestSlate' };

/**
 * NestSlate Admin: the optional e-mail server. The password is sent once and stored encrypted; it is never shown again.
 * Without a server, NestSlate runs with passkeys and in-app notifications only.
 */
@Component({
  selector: 'ns-email-settings-page',
  imports: [FormsModule, RouterLink, TranslocoDirective, TopBar],
  templateUrl: './email-settings.page.html',
  styleUrl: './email-settings.page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EmailSettingsPage implements OnInit {
  private readonly api = inject(AuthApi);
  private readonly session = inject(SessionService);

  /** The form model. */
  protected readonly model = signal<EmailSettings>({ ...EMPTY });

  /** Whether settings are saved on the server. */
  protected readonly configured = signal(false);

  /** New password typed; empty keeps the stored one. */
  protected readonly password = signal('');

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last success message, or `null`. */
  protected readonly notice = signal<string | null>(null);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads the saved settings. */
  async ngOnInit(): Promise<void> {
    await this.run(() => this.load());
  }

  /**
   * Updates one field of the form model.
   * @param field The field to change.
   * @param value The new value.
   */
  protected set<K extends keyof EmailSettings>(field: K, value: EmailSettings[K]): void {
    this.model.update((m) => ({ ...m, [field]: value }));
  }

  /** Saves the settings; the password only when one was typed. */
  protected save(): Promise<void> {
    return this.run(async () => {
      await this.api.saveEmailSettings({ ...this.model(), password: this.password() || null });
      this.password.set('');
      await this.load();
      await this.session.refreshOptions();
      this.notice.set('email.saved');
    });
  }

  /** Sends a test e-mail to the administrator. */
  protected test(): Promise<void> {
    return this.run(async () => {
      await this.api.sendTestEmail();
      this.notice.set('email.testSent');
    });
  }

  private async load(): Promise<void> {
    const saved = await this.api.emailSettings();
    this.configured.set(!!saved);
    this.model.set(saved ? { ...saved } : { ...EMPTY });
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
