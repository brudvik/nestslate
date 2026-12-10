import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** A family the approver can connect the display to. */
export interface PairingFamily {
  /** The family. */
  id: string;
  /** Its name. */
  name: string;
}

/** A display waiting to be connected, as the approver sees it. */
export interface PairingRequest {
  /** The code, to compare with the screen. */
  code: string;
  /** Browser and platform the display reported. */
  deviceInfo: string;
  /** When the code stops working. */
  expiresAtUtc: string;
  /** Why it cannot be approved, or `null`. */
  problem: string | null;
  /** My families. */
  families: PairingFamily[];
}

/** A connected display in a family. */
export interface ConnectedDevice {
  /** The device. */
  id: string;
  /** Its name. */
  name: string;
  /** Who connected it. */
  pairedBy: string;
  /** When. */
  pairedAtUtc: string;
  /** Last contact. */
  lastSeenUtc: string;
  /** Whether I may disconnect it or choose its board. */
  canRevoke: boolean;
  /** The board it shows, or `null`. */
  dashboardId: string | null;
  /** Its own language, or `null` for the family's. */
  locale: string | null;
  /** Its own time zone, or `null` for the family's. */
  timeZone: string | null;
  /** What it does at night, and when. */
  night: NightSetting;
  /** Boards that take turns with the main board, in order; empty shows the main board only. */
  rotation: string[];
  /** How long each board in the rotation stays on screen. */
  rotationSeconds: number;
  /** Whether it stands where guests see it, so widgets marked private are hidden on it. */
  sharedSpace: boolean;
  /** Whether people at it may switch lights and plugs in the family's smart home. */
  allowControl: boolean;
}

/** What a display does at night: nothing, a dimmed board, or only a dim clock. */
export type NightMode = 'Off' | 'Dim' | 'Clock';

/** A display's night setting; times are minutes after midnight in the display's time zone. */
export interface NightSetting {
  /** What it does. */
  mode: NightMode;
  /** Night starts. */
  startMinute: number;
  /** Night ends; earlier than the start when night runs past midnight. */
  endMinute: number;
}

/**
 * A time of day as `HH:mm`, for time inputs.
 * @param minutes Minutes after midnight.
 * @returns The time.
 */
export function clockTime(minutes: number): string {
  return `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`;
}

/**
 * Minutes after midnight from a time input's `HH:mm`.
 * @param time The time.
 * @returns The minutes, or `null` when not a time.
 */
export function minutesOf(time: string): number | null {
  const m = /^(\d{1,2}):(\d{2})$/.exec(time);
  if (!m || Number(m[1]) > 23 || Number(m[2]) > 59) return null;
  return Number(m[1]) * 60 + Number(m[2]);
}

/** Typed calls for NestSlate Connect: approving displays and a family's display list. */
@Injectable({ providedIn: 'root' })
export class DevicesApi {
  private readonly http = inject(HttpClient);

  /** @returns The pairing request for a code; rejects with 404 `pairing.not_found`. */
  request = (code: string): Promise<PairingRequest> =>
    firstValueFrom(this.http.get<PairingRequest>(`/api/connect/requests/${encodeURIComponent(code)}`));

  /** @returns The new device's id. */
  approve = (code: string, familyId: string, name: string): Promise<{ id: string }> =>
    firstValueFrom(this.http.post<{ id: string }>(`/api/connect/requests/${encodeURIComponent(code)}/approve`, { familyId, name }));

  /** @returns The family's connected displays. */
  list = (familyId: string): Promise<ConnectedDevice[]> =>
    firstValueFrom(this.http.get<ConnectedDevice[]>(`/api/families/${familyId}/devices`));

  /** Renames a display and sets its own language and time zone (`null` for the family's). */
  configure = (familyId: string, deviceId: string, settings: { name: string; locale: string | null; timeZone: string | null }): Promise<void> =>
    firstValueFrom(this.http.put<void>(`/api/families/${familyId}/devices/${deviceId}`, settings));

  /**
   * Lets a display switch things in the smart home, or not. Family administrators only.
   * @param familyId The family.
   * @param deviceId The display.
   * @param allow Whether it may.
   * @returns When saved.
   */
  setControl = (familyId: string, deviceId: string, allow: boolean): Promise<void> =>
    firstValueFrom(this.http.put<void>(`/api/families/${familyId}/devices/${deviceId}/control`, { allow }));

  /** Marks a display as standing where guests see it; widgets marked private disappear from it at once. */
  setSharedSpace = (familyId: string, deviceId: string, shared: boolean): Promise<void> =>
    firstValueFrom(this.http.put<void>(`/api/families/${familyId}/devices/${deviceId}/shared`, { shared }));

  /** Lets a display take turns between its main board and up to four more. */
  setRotation = (familyId: string, deviceId: string, boards: string[], seconds: number): Promise<void> =>
    firstValueFrom(this.http.put<void>(`/api/families/${familyId}/devices/${deviceId}/rotation`, { boards, seconds }));

  /** Sets what a display does at night, and when. */
  setNight = (familyId: string, deviceId: string, night: NightSetting): Promise<void> =>
    firstValueFrom(this.http.put<void>(`/api/families/${familyId}/devices/${deviceId}/night`, night));

  /** Disconnects a display at once. */
  revoke = (familyId: string, deviceId: string): Promise<void> =>
    firstValueFrom(this.http.delete<void>(`/api/families/${familyId}/devices/${deviceId}`));
}
