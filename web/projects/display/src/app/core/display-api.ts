import { Injectable } from '@angular/core';
import { BoardLayoutView, BoardWidget, WidgetData } from 'widgets';

/** What the API answers when a display asks to be connected. */
export interface PairingStarted {
  /** The pairing session. */
  sessionId: string;
  /** The code to show, `ABCD-EFGH`. */
  code: string;
  /** Portal link for the QR code. */
  link: string;
  /** The display's device token; works once a family member approves. */
  token: string;
  /** When the code stops working (ISO 8601). */
  expiresAtUtc: string;
}

/** Where the display stands, judged by the server from its token. */
export type DisplayState = 'Unknown' | 'Pairing' | 'Expired' | 'Paired' | 'Revoked';

/** The display's status. */
export interface DisplayStatus {
  /** Where it stands. */
  state: DisplayState;
  /** The device, once paired. */
  deviceId?: string | null;
  /** The display's name, once paired. */
  deviceName?: string | null;
  /** The family's name, once paired. */
  familyName?: string | null;
  /** The family's language, once paired. */
  locale?: string | null;
  /** The family's time zone, once paired. */
  timeZone?: string | null;
  /** What the display does at night, and when (minutes after midnight in its time zone), once paired. */
  night?: { mode: 'Off' | 'Dim' | 'Clock'; startMinute: number; endMinute: number } | null;
  /** Whether the display should fetch a new token ({@link DisplayApi.renewToken}); every 30 days. */
  tokenDue?: boolean;
}

/** The board a paired display draws. */
export interface DisplayBoard {
  /** The board. */
  id: string;
  /** Its name. */
  name: string;
  /** When it was last saved. */
  updatedAtUtc: string;
  /** Its widgets. */
  widgets: BoardWidget[];
  /** Other layouts for parts of the day; the display picks by its own clock. */
  layouts?: BoardLayoutView[];
  /** Data for the widgets that use a source (weather, calendar, waste), by widget id; refreshed with every poll. */
  data?: Record<string, WidgetData>;
  /** Boards that take turns with this one, in order; their data is in {@link DisplayBoard.data}. */
  rotation?: RotationBoard[];
  /** How long each board in the rotation stays on screen. */
  rotationSeconds?: number;
  /** Whether people here may switch lights and plugs in the smart home. */
  canControl?: boolean;
}

/** A board that takes turns with the display's main board. */
export interface RotationBoard {
  /** The board. */
  id: string;
  /** Its name. */
  name: string;
  /** Its widgets. */
  widgets: BoardWidget[];
  /** Its layouts for parts of the day. */
  layouts?: BoardLayoutView[];
}

/**
 * The HTTP calls a display makes. Plain `fetch` with the token as a bearer header: a display has no cookies and
 * no account. Errors (no network, server down) reject, so the caller can show «no contact» and retry.
 */
@Injectable({ providedIn: 'root' })
export class DisplayApi {
  /**
   * Asks for a pairing code and a future device token.
   * @param deviceInfo Browser and platform, shown to the person approving.
   * @returns The code, link and token.
   */
  async startPairing(deviceInfo: string): Promise<PairingStarted> {
    const response = await fetch('/api/connect/sessions', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ deviceInfo }),
    });
    if (!response.ok) throw new Error(`pairing ${response.status}`);
    return response.json();
  }

  /**
   * Fetches the board to draw.
   * @param token The device token.
   * @returns The board, or `null` when the display has none yet.
   */
  async board(token: string): Promise<DisplayBoard | null> {
    const response = await fetch('/api/display/board', { headers: { Authorization: `Bearer ${token}` } });
    if (response.status === 204) return null;
    if (!response.ok) throw new Error(`board ${response.status}`);
    return response.json();
  }

  /**
   * Fetches a new device token. The old one keeps working until the display calls with the new one.
   * @param token The current device token.
   * @returns The new token.
   */
  async renewToken(token: string): Promise<string> {
    const response = await fetch('/api/display/token', { method: 'POST', headers: { Authorization: `Bearer ${token}` } });
    if (!response.ok) throw new Error(`token ${response.status}`);
    return ((await response.json()) as { token: string }).token;
  }

  /**
   * Asks where the display stands.
   * @param token The device token, or `null`.
   * @returns The status.
   */
  async status(token: string | null): Promise<DisplayStatus> {
    const response = await fetch('/api/display/status', { headers: token ? { Authorization: `Bearer ${token}` } : {} });
    if (!response.ok) throw new Error(`status ${response.status}`);
    return response.json();
  }
}

/**
 * Short description of this browser for the approver («Chrome on Android»), so a QR code from another screen stands
 * out. Coarse on purpose: nothing that identifies the household.
 * @param userAgent `navigator.userAgent`.
 * @returns The description.
 */
export function describeDevice(userAgent: string): string {
  const browser = /Edg\//.test(userAgent) ? 'Edge' : /Firefox\//.test(userAgent) ? 'Firefox'
    : /Chrome\//.test(userAgent) ? 'Chrome' : /Safari\//.test(userAgent) ? 'Safari' : 'Browser';
  const platform = /Android/.test(userAgent) ? 'Android' : /iPad|iPhone/.test(userAgent) ? 'iOS'
    : /Tizen|Web0S|SMART-TV|SmartTV/i.test(userAgent) ? 'TV' : /CrOS/.test(userAgent) ? 'ChromeOS'
    : /Windows/.test(userAgent) ? 'Windows' : /Mac OS X/.test(userAgent) ? 'macOS' : /Linux/.test(userAgent) ? 'Linux' : '';
  return platform ? `${browser} · ${platform}` : browser;
}
