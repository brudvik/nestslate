import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** Usage and health in numbers; never anything inside a family. */
export interface PlatformCounts {
  /** Families. */
  families: number;
  /** Connected displays. */
  displays: number;
  /** Displays heard from in the last ten minutes. */
  displaysOnline: number;
  /** Boards. */
  boards: number;
  /** Calendar and waste links. */
  sources: number;
  /** Fetched data whose last fetch failed. */
  snapshotsFailing: number;
  /** Latest successful fetch, or `null`. */
  lastFetchUtc: string | null;
  /** Whether an e-mail server is set. */
  emailConfigured: boolean;
  /** Whether the MET contact is set. */
  weatherEnabled: boolean;
  /** Whether the Entur client name is set. */
  transitEnabled: boolean;
}

/** NestSlate Admin's overview. */
export interface SystemOverview {
  /** NestSlate's version. */
  version: string;
  /** The .NET runtime. */
  runtime: string;
  /** When the API started. */
  startedAtUtc: string;
  /** The database. */
  database: { version: string; target: string; fromConfiguration: boolean; pending: string[] };
  /** Accounts. */
  users: number;
  /** Counts, or `null` while migrations are pending. */
  counts: PlatformCounts | null;
}

/** Typed calls for NestSlate Admin › Overview (site administrator only). */
@Injectable({ providedIn: 'root' })
export class SystemApi {
  private readonly http = inject(HttpClient);

  /** @returns The overview. */
  overview = (): Promise<SystemOverview> => firstValueFrom(this.http.get<SystemOverview>('/api/admin/system'));

  /** Applies pending migrations, with a database administrator account when given (used once, never stored). */
  migrate = (adminUserName: string, adminPassword: string): Promise<void> =>
    firstValueFrom(this.http.post<void>('/api/admin/system/migrate', { adminUserName, adminPassword }));
}
