import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { AuthApi, SetupStatus } from '../../core/auth/auth-api';
import { SessionService } from '../../core/auth/session.service';
import { passkeysSupported } from '../../core/auth/webauthn';
import { errorKey } from '../../core/http/api-error';
import { BrandPanel } from '../../shared/brand-panel/brand-panel';
import { LanguagePicker } from '../../shared/language-picker';
import { DatabaseStep } from './database-step';

/**
 * First-run setup, shown only while no site administrator exists. Step 1 (only when no database is configured): the
 * MySQL 8.4 database, see {@link DatabaseStep}. Step 2: an e-mail address and a name, then a passkey; the site
 * administrator is created and signed in. The setup code is asked for only when the API says
 * this browser needs it (not on the server's local network, or after the first hour), with where to find it.
 */
@Component({
  selector: 'ns-setup-page',
  imports: [FormsModule, TranslocoDirective, BrandPanel, LanguagePicker, DatabaseStep],
  templateUrl: './setup.page.html',
  styleUrl: '../../shared/auth-layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SetupPage implements OnInit {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private readonly api = inject(AuthApi);

  /** What the API says about setup for this browser; `null` while loading. */
  protected readonly status = signal<SetupStatus | null>(null);

  /** The setup code, prefilled from `?code=` when the log's link is used. */
  protected readonly code = signal(new URLSearchParams(location.search).get('code') ?? '');

  /** The code to send: empty when the API does not require one. */
  protected readonly sentCode = computed(() => (this.status()?.codeRequired ? this.code().trim() : ''));

  /** The site administrator's e-mail address. */
  protected readonly email = signal('');

  /** The site administrator's name. */
  protected readonly name = signal('');

  /** Whether the passkey ceremony is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(passkeysSupported() ? null : 'errors.passkeyUnsupported');

  /** Loads which step is next and whether this browser needs the setup code. */
  ngOnInit(): Promise<void> {
    return this.loadStatus();
  }

  /** Reloads the setup status, for example after the database step is saved. */
  protected async loadStatus(): Promise<void> {
    try {
      this.status.set(await this.api.setupStatus());
    } catch (e) {
      this.error.set(errorKey(e));
    }
  }

  /** Creates the passkey and the site administrator, then opens the portal. */
  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.session.completeSetup(this.sentCode(), this.email().trim(), this.name().trim());
      await this.router.navigateByUrl('/');
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
