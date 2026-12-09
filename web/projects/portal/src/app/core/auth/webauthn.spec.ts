import { fromBase64Url, toBase64Url, toCreationOptions, toRequestOptions } from './webauthn';

/** Tests for the pure WebAuthn conversions; the browser ceremonies themselves need a real authenticator. */
describe('webauthn', () => {
  it('round-trips base64url without padding', () => {
    const bytes = new Uint8Array([0, 1, 2, 250, 251, 252, 253, 254, 255]);
    const text = toBase64Url(bytes);
    expect(text).not.toContain('=');
    expect(text).not.toMatch(/[+/]/);
    expect(Array.from(fromBase64Url(text))).toEqual(Array.from(bytes));
  });

  it('decodes challenge, user id and excluded credentials in creation options', () => {
    const options = toCreationOptions({
      challenge: 'AQID',
      user: { id: 'BAUG', name: 'a@b.no', displayName: 'A' },
      excludeCredentials: [{ type: 'public-key', id: 'BwgJ' }],
      rp: { id: 'localhost', name: 'localhost' },
    });
    expect(Array.from(new Uint8Array(options.challenge as ArrayBuffer))).toEqual([1, 2, 3]);
    expect(Array.from(new Uint8Array(options.user.id as ArrayBuffer))).toEqual([4, 5, 6]);
    expect(Array.from(new Uint8Array(options.excludeCredentials![0].id as ArrayBuffer))).toEqual([7, 8, 9]);
    expect(options.user.name).toBe('a@b.no');
  });

  it('keeps allowCredentials undefined when the server sends none', () => {
    const options = toRequestOptions({ challenge: 'AQID', rpId: 'localhost' });
    expect(options.allowCredentials).toBeUndefined();
    expect(options.rpId).toBe('localhost');
  });
});
