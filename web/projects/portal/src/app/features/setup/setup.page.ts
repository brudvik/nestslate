import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionService } from '../../core/auth/session.service';
import { passkeysSupported } from '../../core/auth/webauthn';
import { errorKey } from '../../core/http/api-error';
import { BrandPanel } from '../../shared/brand-panel/brand-panel';
import { LanguagePicker } from '../../shared/language-picker';

/**
 * First-run setup: shown only while no site administrator exists. The person enters the setup code from the
 * server log, an e-mail address and a name, then creates a passkey; the account is created and signed in.
 */
@Component({
  selector: 'ns-setup-page',
  imports: [FormsModule, TranslocoDirective, BrandPanel, LanguagePicker],
  templateUrl: './setup.page.html',
  styleUrl: '../../shared/auth-layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SetupPage {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);

  /** The setup code, prefilled from `?code=` when the log's link is used. */
  protected readonly code = signal(new URLSearchParams(location.search).get('code') ?? '');

  /** The site administrator's e-mail address. */
  protected readonly email = signal('');

  /** The site administrator's name. */
  protected readonly name = signal('');

  /** Whether the passkey ceremony is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(passkeysSupported() ? null : 'errors.passkeyUnsupported');

  /** Creates the passkey and the site administrator, then opens the portal. */
  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.session.completeSetup(this.code().trim(), this.email().trim(), this.name().trim());
      await this.router.navigateByUrl('/');
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
