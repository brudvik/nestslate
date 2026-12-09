import { HttpErrorResponse } from '@angular/common/http';
import { PasskeyCancelledError } from '../auth/webauthn';
import { errorKey } from './api-error';

/** Tests that every kind of failure maps to a translation key. */
describe('errorKey', () => {
  it('uses the code the API sends', () => {
    const error = new HttpErrorResponse({ status: 400, error: { code: 'auth.invalid_code' } });
    expect(errorKey(error)).toBe('errors.auth.invalid_code');
  });

  it('maps network failures and rate limiting', () => {
    expect(errorKey(new HttpErrorResponse({ status: 0 }))).toBe('errors.network');
    expect(errorKey(new HttpErrorResponse({ status: 429 }))).toBe('errors.rateLimited');
  });

  it('maps a cancelled passkey dialog', () => {
    expect(errorKey(new PasskeyCancelledError())).toBe('errors.passkeyCancelled');
  });

  it('falls back to a generic message for anything unexpected', () => {
    expect(errorKey(new Error('boom'))).toBe('errors.generic');
    expect(errorKey(new HttpErrorResponse({ status: 500, error: '<html>' }))).toBe('errors.generic');
  });
});
