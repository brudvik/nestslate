import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { AuthApi } from '../../core/auth/auth-api';
import { SessionService } from '../../core/auth/session.service';
import { passkeysSupported } from '../../core/auth/webauthn';
import { errorKey } from '../../core/http/api-error';
import { BrandPanel } from '../../shared/brand-panel/brand-panel';
import { LanguagePicker } from '../../shared/language-picker';

/** Which part of the e-mail flow is shown. */
type EmailStep = 'address' | 'code';

/**
 * Sign-in. A passkey is the main way in; a one-time e-mail code is offered only when the site administrator has
 * configured an e-mail server. The site administrator always uses a passkey.
 */
@Component({
  selector: 'ns-sign-in-page',
  imports: [FormsModule, TranslocoDirective, BrandPanel, LanguagePicker],
  templateUrl: './sign-in.page.html',
  styleUrl: '../../shared/auth-layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SignInPage {
  private readonly session = inject(SessionService);
  private readonly api = inject(AuthApi);
  private readonly router = inject(Router);

  /** Whether sign-in by e-mail code is offered. */
  protected readonly emailCodes = computed(() => this.session.options()?.emailCodes ?? false);

  /** Whether the browser supports passkeys. */
  protected readonly passkeys = passkeysSupported();

  /** The e-mail flow's current step. */
  protected readonly step = signal<EmailStep>('address');

  /** The e-mail address typed. */
  protected readonly email = signal('');

  /** The code typed. */
  protected readonly code = signal('');

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Signs in with a passkey on this device. */
  protected signInWithPasskey(): Promise<void> {
    return this.run(() => this.session.signInWithPasskey(), true);
  }

  /** Sends a one-time code to the address. */
  protected sendCode(): Promise<void> {
    return this.run(async () => {
      await this.api.requestEmailCode(this.email().trim());
      this.step.set('code');
    });
  }

  /** Signs in with the code. */
  protected verifyCode(): Promise<void> {
    return this.run(() => this.session.signInWithEmailCode(this.email().trim(), this.code().trim()), true);
  }

  /** Goes back to typing an address. */
  protected otherAddress(): void {
    this.step.set('address');
    this.code.set('');
    this.error.set(null);
  }

  /** Where to go after signing in: a local path from `?returnUrl=` (for example an invitation), else home. */
  private returnUrl(): string {
    const target = new URLSearchParams(location.search).get('returnUrl') ?? '';
    return target.startsWith('/') && !target.startsWith('//') && !target.includes('\\') ? target : '/';
  }

  private async run(action: () => Promise<void>, openPortal = false): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await action();
      if (openPortal) await this.router.navigateByUrl(this.returnUrl());
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
