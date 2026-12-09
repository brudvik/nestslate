import { HttpErrorResponse } from '@angular/common/http';
import { PasskeyCancelledError } from '../auth/webauthn';

/**
 * Maps any error from an API call or a passkey ceremony to a translation key under `errors.*`, so components
 * can show it in the person's language. The API sends keys such as `auth.invalid_code`, never display text.
 * @param error What was thrown.
 * @returns A translation key, for example `errors.auth.invalid_code`.
 */
export function errorKey(error: unknown): string {
  if (error instanceof PasskeyCancelledError) return 'errors.passkeyCancelled';
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) return 'errors.network';
    if (error.status === 429) return 'errors.rateLimited';
    const code = (error.error as { code?: unknown } | null)?.code;
    if (typeof code === 'string' && /^[a-z]+\.[a-z_]+$/.test(code)) return `errors.${code}`;
  }
  return 'errors.generic';
}
