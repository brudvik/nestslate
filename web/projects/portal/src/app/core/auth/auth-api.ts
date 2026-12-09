import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Json } from './webauthn';

/** What the sign-in page may offer (`GET /api/auth/options`). */
export interface AuthOptions {
  /** First-run setup is open: no site administrator exists yet. */
  setupOpen: boolean;
  /** An e-mail server is configured, so sign-in by e-mail code is offered. */
  emailCodes: boolean;
}

/** First-run setup status (`GET /api/setup`). */
export interface SetupStatus {
  /** No site administrator exists yet. */
  open: boolean;
  /** Which step is next: `database` until a database is configured, then `admin`; `null` when setup is closed. */
  step: 'database' | 'admin' | null;
  /** This browser must give the setup code (not on the local network, after the first hour, or required by the operator). */
  codeRequired: boolean;
  /** Where the code is on the server, relative to the NestSlate folder; `null` when no code is needed. */
  codeFile: string | null;
}

/** The database step of first-run setup. The administrator account is used once and never stored. */
export interface DatabaseSetup {
  /** The setup code, when required; otherwise empty. */
  code: string;
  /** MySQL host name or IP address. */
  host: string;
  /** MySQL port. */
  port: number;
  /** Database name. */
  database: string;
  /** The application's MySQL account (stored). */
  userName: string;
  /** Its password (stored encrypted). */
  password: string;
  /** Optional administrator that creates the database and tables. */
  adminUserName: string | null;
  /** The administrator's password. */
  adminPassword: string | null;
}

/** The signed-in account (`GET /api/auth/me`). */
export interface Me {
  /** Account id. */
  id: string;
  /** E-mail address. */
  email: string;
  /** Name shown in the app. */
  displayName: string;
  /** Preferred language: `nb` or `en`. */
  locale: string;
  /** Platform roles, for example `SiteAdmin`. */
  roles: string[];
  /** How this session signed in: `passkey` or `email-code`. */
  method: string | null;
  /** Number of registered passkeys. */
  passkeys: number;
}

/** A registered passkey. */
export interface Passkey {
  /** Credential id, base64url. */
  id: string;
  /** Name given when it was added. */
  name: string | null;
  /** When it was added (ISO 8601). */
  createdAt: string;
}

/** The e-mail server settings as NestSlate Admin shows them. */
export interface EmailSettings {
  /** SMTP host name. */
  host: string;
  /** SMTP port. */
  port: number;
  /** `None`, `StartTls` or `SslOnConnect`. */
  security: 'None' | 'StartTls' | 'SslOnConnect';
  /** User name, or empty. */
  userName: string;
  /** Whether a password is stored. */
  hasPassword?: boolean;
  /** New password when saving; omitted keeps the stored one. */
  password?: string | null;
  /** Sender address. */
  fromAddress: string;
  /** Sender name. */
  fromName: string;
}

/**
 * Typed calls to the NestSlate API's account endpoints. Stateless: {@link SessionService} keeps the session state.
 * Every call goes through the dev proxy (or the same host in production), so the session cookie is sent automatically.
 */
@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly http = inject(HttpClient);

  /** @returns What the sign-in page may offer. */
  options = (): Promise<AuthOptions> => firstValueFrom(this.http.get<AuthOptions>('/api/auth/options'));

  /** @returns The signed-in account; rejects with 401 when signed out. */
  me = (): Promise<Me> => firstValueFrom(this.http.get<Me>('/api/auth/me'));

  /** Ends the session. */
  signOut = (): Promise<void> => this.post('/api/auth/sign-out', {});

  /** @returns WebAuthn request options for signing in. */
  passkeyRequestOptions = (): Promise<Json> => this.post('/api/auth/passkey/options', {});

  /** Signs in with a passkey assertion. */
  passkeySignIn = (credential: Json): Promise<void> => this.post('/api/auth/passkey', { credential });

  /** Asks for a one-time e-mail code. */
  requestEmailCode = (email: string): Promise<void> => this.post('/api/auth/email-code', { email });

  /** Signs in with a one-time e-mail code. */
  verifyEmailCode = (email: string, code: string): Promise<void> => this.post('/api/auth/email-code/verify', { email, code });

  /** @returns Whether first-run setup is open and whether this browser needs the setup code. */
  setupStatus = (): Promise<SetupStatus> => firstValueFrom(this.http.get<SetupStatus>('/api/setup'));

  /** @returns The MySQL version when the settings work; rejects with a `database.*` code otherwise. */
  testDatabase = (settings: DatabaseSetup): Promise<{ version: string }> => this.post('/api/setup/database/test', settings);

  /** Creates the tables (and the database, with an administrator) and saves the settings. */
  saveDatabase = (settings: DatabaseSetup): Promise<void> => this.post('/api/setup/database', settings);

  /** @returns WebAuthn creation options for the new site administrator, after checking the setup code when required. */
  setupOptions = (code: string, email: string, displayName: string): Promise<Json> =>
    this.post('/api/setup/passkey/options', { code, email, displayName });

  /** Creates the site administrator with the new passkey and signs in. */
  setupComplete = (code: string, credential: Json, locale: string): Promise<void> =>
    this.post('/api/setup/complete', { code, credential, locale });

  /** @returns The current account's passkeys. */
  passkeys = (): Promise<Passkey[]> => firstValueFrom(this.http.get<Passkey[]>('/api/account/passkeys'));

  /** @returns WebAuthn creation options for a new passkey on the current account. */
  passkeyCreationOptions = (): Promise<Json> => this.post('/api/account/passkeys/options', {});

  /** Stores a new passkey on the current account. */
  addPasskey = (credential: Json, name: string): Promise<Passkey> => this.post('/api/account/passkeys', { credential, name });

  /** Removes a passkey from the current account. */
  removePasskey = (id: string): Promise<void> =>
    firstValueFrom(this.http.delete<void>(`/api/account/passkeys/${encodeURIComponent(id)}`));

  /** @returns The e-mail server settings, or `null` when none are saved. */
  emailSettings = (): Promise<EmailSettings | null> => firstValueFrom(this.http.get<EmailSettings | null>('/api/admin/email'));

  /** Saves the e-mail server settings. */
  saveEmailSettings = (settings: EmailSettings): Promise<void> => firstValueFrom(this.http.put<void>('/api/admin/email', settings));

  /** Sends a test e-mail to the site administrator. */
  sendTestEmail = (): Promise<void> => this.post('/api/admin/email/test', {});

  private post<T>(url: string, body: object): Promise<T> {
    return firstValueFrom(this.http.post<T>(url, body));
  }
}
