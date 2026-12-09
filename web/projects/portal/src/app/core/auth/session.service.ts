import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { AuthApi, AuthOptions, Me } from './auth-api';
import { createPasskey, getPasskey } from './webauthn';
import { LanguageService } from '../i18n/language.service';

/**
 * The portal's session state: who is signed in and what sign-in may offer. Components read the signals; every change
 * of session (sign-in, setup, sign-out) goes through this service so the state stays consistent.
 */
@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly api = inject(AuthApi);
  private readonly language = inject(LanguageService);

  /** The signed-in account, or `null` when signed out. `undefined` until the first check has finished. */
  readonly me = signal<Me | null | undefined>(undefined);

  /** What the sign-in page may offer; `null` until loaded. */
  readonly options = signal<AuthOptions | null>(null);

  /** Whether someone is signed in. */
  readonly signedIn = computed(() => !!this.me());

  /** Whether the signed-in account may create families. */
  readonly isFamilyAdmin = computed(() => this.me()?.roles.includes('FamilyAdmin') ?? false);

  /** Whether the signed-in account is the site administrator. */
  readonly isSiteAdmin = computed(() => this.me()?.roles.includes('SiteAdmin') ?? false);

  /**
   * Loads the options and the current account once; later calls return the cached state.
   * @returns Resolves when both are known.
   */
  async ensureLoaded(): Promise<void> {
    if (this.me() !== undefined && this.options()) return;
    await this.refreshOptions();
    // While setup is open nobody can be signed in, and the API may not even have a database yet.
    if (this.options()?.setupOpen) this.me.set(null);
    else await this.refreshMe();
  }

  /** Reloads what the sign-in page may offer. */
  async refreshOptions(): Promise<void> {
    this.options.set(await this.api.options());
  }

  /** Reloads the current account; a 401 means signed out. */
  async refreshMe(): Promise<void> {
    try {
      const me = await this.api.me();
      this.me.set(me);
      this.language.use(me.locale);
    } catch (e) {
      if (e instanceof HttpErrorResponse && e.status === 401) this.me.set(null);
      else throw e;
    }
  }

  /** Signs in with a passkey on this device (discoverable, no e-mail needed). */
  async signInWithPasskey(): Promise<void> {
    const credential = await getPasskey(await this.api.passkeyRequestOptions());
    await this.api.passkeySignIn(credential);
    await this.refreshMe();
  }

  /**
   * Signs in with a one-time e-mail code.
   * @param email The address the code was sent to.
   * @param code The six digits from the e-mail.
   */
  async signInWithEmailCode(email: string, code: string): Promise<void> {
    await this.api.verifyEmailCode(email, code);
    await this.refreshMe();
  }

  /**
   * First-run setup: checks the setup code, creates a passkey and the site administrator, and signs in.
   * @param code The setup code from the server log.
   * @param email The site administrator's e-mail address.
   * @param displayName The site administrator's name.
   */
  async completeSetup(code: string, email: string, displayName: string): Promise<void> {
    const credential = await createPasskey(await this.api.setupOptions(code, email, displayName));
    await this.api.setupComplete(code, credential, this.language.current());
    await Promise.all([this.refreshOptions(), this.refreshMe()]);
  }

  /** Ends the session. */
  async signOut(): Promise<void> {
    await this.api.signOut();
    this.me.set(null);
  }
}
