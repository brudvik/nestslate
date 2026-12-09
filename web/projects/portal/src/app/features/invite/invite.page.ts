import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionService } from '../../core/auth/session.service';
import { createPasskey, passkeysSupported } from '../../core/auth/webauthn';
import { FamiliesApi, InvitationPreview } from '../../core/families/families-api';
import { errorKey } from '../../core/http/api-error';
import { LanguageService } from '../../core/i18n/language.service';
import { BrandPanel } from '../../shared/brand-panel/brand-panel';
import { LanguagePicker } from '../../shared/language-picker';

/**
 * The page an invitation link opens (`/invite/:token`). Signed out: name, e-mail and a passkey make the account and
 * use the invitation in one go. Signed in: one button joins with the current account.
 */
@Component({
  selector: 'ns-invite-page',
  imports: [FormsModule, RouterLink, TranslocoDirective, BrandPanel, LanguagePicker],
  templateUrl: './invite.page.html',
  styleUrl: '../../shared/auth-layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InvitePage implements OnInit {
  private readonly api = inject(FamiliesApi);
  private readonly router = inject(Router);
  private readonly language = inject(LanguageService);

  /** The session, read by the template. */
  protected readonly session = inject(SessionService);

  /** The token from the route. */
  readonly token = input.required<string>();

  /** What the invitation gives; `null` while loading. */
  protected readonly preview = signal<InvitationPreview | null>(null);

  /** The new account's e-mail address. */
  protected readonly email = signal('');

  /** The new account's name. */
  protected readonly name = signal('');

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Whether passkeys work in this browser. */
  protected readonly passkeys = passkeysSupported();

  /** Loads the invitation and whether someone is signed in. */
  async ngOnInit(): Promise<void> {
    try {
      await this.session.ensureLoaded();
      const preview = await this.api.preview(this.token());
      this.preview.set(preview);
      this.email.set(preview.email ?? '');
      if (preview.problem) this.error.set(`errors.${preview.problem}`);
    } catch (e) {
      this.error.set(errorKey(e));
    }
  }

  /** Creates the account with a passkey and accepts. */
  protected create(): Promise<void> {
    return this.run(async () => {
      const options = await this.api.acceptOptions(this.token(), this.email().trim(), this.name().trim());
      await this.api.accept(this.token(), await createPasskey(options), this.language.current());
    });
  }

  /** Joins with the signed-in account. */
  protected join(): Promise<void> {
    return this.run(() => this.api.join(this.token()));
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await action();
      await this.session.refreshMe();
      await this.router.navigateByUrl('/');
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
