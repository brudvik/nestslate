/**
 * WebAuthn helpers: convert the JSON options from the NestSlate API (ASP.NET Core Identity) into the binary
 * structures `navigator.credentials` expects, and the resulting credential back into JSON for the API.
 *
 * The browser's own `PublicKeyCredential.parse*OptionsFromJSON` / `toJSON()` are not available everywhere yet,
 * so the conversion is done here with base64url, which is all the format needs.
 */

/** A JSON object as sent by the API. */
export type Json = Record<string, unknown>;

/**
 * Decodes base64url (no padding) into bytes.
 * @param value The base64url text.
 * @returns The decoded bytes.
 */
export function fromBase64Url(value: string): Uint8Array<ArrayBuffer> {
  const base64 = value.replace(/-/g, '+').replace(/_/g, '/').padEnd(Math.ceil(value.length / 4) * 4, '=');
  const binary = atob(base64);
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
  return bytes;
}

/**
 * Encodes bytes as base64url without padding.
 * @param buffer The bytes.
 * @returns The base64url text.
 */
export function toBase64Url(buffer: ArrayBuffer | ArrayBufferView): string {
  const bytes = buffer instanceof ArrayBuffer ? new Uint8Array(buffer) : new Uint8Array(buffer.buffer, buffer.byteOffset, buffer.byteLength);
  let binary = '';
  for (const b of bytes) binary += String.fromCharCode(b);
  return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

/** Converts each `{ id }` descriptor's id from base64url to bytes. */
function descriptors(list: unknown): PublicKeyCredentialDescriptor[] | undefined {
  if (!Array.isArray(list)) return undefined;
  return list.map((d: Json) => ({ ...d, id: fromBase64Url(d['id'] as string) }) as unknown as PublicKeyCredentialDescriptor);
}

/**
 * Turns creation options JSON (registering a passkey) into `PublicKeyCredentialCreationOptions`.
 * @param json The options from the API.
 * @returns Options for `navigator.credentials.create`.
 */
export function toCreationOptions(json: Json): PublicKeyCredentialCreationOptions {
  const user = json['user'] as Json;
  return {
    ...(json as object),
    challenge: fromBase64Url(json['challenge'] as string),
    user: { ...(user as object), id: fromBase64Url(user['id'] as string) } as unknown as PublicKeyCredentialUserEntity,
    excludeCredentials: descriptors(json['excludeCredentials']),
  } as unknown as PublicKeyCredentialCreationOptions;
}

/**
 * Turns request options JSON (signing in with a passkey) into `PublicKeyCredentialRequestOptions`.
 * @param json The options from the API.
 * @returns Options for `navigator.credentials.get`.
 */
export function toRequestOptions(json: Json): PublicKeyCredentialRequestOptions {
  return {
    ...(json as object),
    challenge: fromBase64Url(json['challenge'] as string),
    allowCredentials: descriptors(json['allowCredentials']),
  } as unknown as PublicKeyCredentialRequestOptions;
}

/**
 * Serialises a credential from `navigator.credentials` into the JSON the API expects
 * (the same shape as `PublicKeyCredential.toJSON()`).
 * @param credential The credential the browser returned.
 * @returns The credential as JSON.
 */
export function credentialToJson(credential: PublicKeyCredential): Json {
  const r = credential.response as AuthenticatorAttestationResponse & AuthenticatorAssertionResponse;
  const response: Json = { clientDataJSON: toBase64Url(r.clientDataJSON) };
  if ('attestationObject' in r && r.attestationObject) {
    response['attestationObject'] = toBase64Url(r.attestationObject);
    response['transports'] = typeof r.getTransports === 'function' ? r.getTransports() : [];
  }
  if ('authenticatorData' in r && r.authenticatorData) {
    response['authenticatorData'] = toBase64Url(r.authenticatorData);
    response['signature'] = toBase64Url(r.signature);
    response['userHandle'] = r.userHandle ? toBase64Url(r.userHandle) : null;
  }
  return {
    id: credential.id,
    rawId: toBase64Url(credential.rawId),
    type: credential.type,
    authenticatorAttachment: credential.authenticatorAttachment ?? null,
    clientExtensionResults: credential.getClientExtensionResults(),
    response,
  };
}

/**
 * Whether this browser can use passkeys at all.
 * @returns `true` when the WebAuthn API is present.
 */
export function passkeysSupported(): boolean {
  return typeof window !== 'undefined' && 'PublicKeyCredential' in window && !!navigator.credentials;
}

/** Thrown when the person cancels the browser's passkey dialog or it times out. */
export class PasskeyCancelledError extends Error {
  /** Creates the error. */
  constructor() {
    super('The passkey ceremony was cancelled.');
  }
}

/**
 * Runs `navigator.credentials.create` and returns the new credential as JSON.
 * @param options Creation options JSON from the API.
 * @returns The credential JSON to send back.
 */
export async function createPasskey(options: Json): Promise<Json> {
  const credential = await ceremony(() => navigator.credentials.create({ publicKey: toCreationOptions(options) }));
  return credentialToJson(credential);
}

/**
 * Runs `navigator.credentials.get` and returns the assertion as JSON.
 * @param options Request options JSON from the API.
 * @returns The credential JSON to send back.
 */
export async function getPasskey(options: Json): Promise<Json> {
  const credential = await ceremony(() => navigator.credentials.get({ publicKey: toRequestOptions(options) }));
  return credentialToJson(credential);
}

/** Runs a ceremony and maps cancellation (NotAllowedError, AbortError or no result) to {@link PasskeyCancelledError}. */
async function ceremony(run: () => Promise<Credential | null>): Promise<PublicKeyCredential> {
  try {
    const credential = await run();
    if (!credential) throw new PasskeyCancelledError();
    return credential as PublicKeyCredential;
  } catch (e) {
    if (e instanceof DOMException && (e.name === 'NotAllowedError' || e.name === 'AbortError')) throw new PasskeyCancelledError();
    throw e;
  }
}
