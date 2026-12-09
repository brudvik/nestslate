import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** What a family source feeds. */
export type SourceKind = 'Calendar' | 'Waste';

/** A family's ICS source. The link itself never comes back from the server, only its host. */
export interface FamilySource {
  /** The source. */
  id: string;
  /** Calendar or waste collection. */
  kind: SourceKind;
  /** Its name. */
  name: string;
  /** The link's host, so people recognise it. */
  host: string;
  /** Last successful fetch, or `null`. */
  fetchedAtUtc: string | null;
  /** Error code of the last attempt, or `null`. */
  error: string | null;
}

/** A place from Kartverket's place-name register, for the weather widget. */
export interface Place {
  /** The name. */
  name: string;
  /** Its municipality. */
  municipality: string | null;
  /** What kind of place, in Norwegian. */
  type: string | null;
  /** Latitude. */
  latitude: number;
  /** Longitude. */
  longitude: number;
}

/** Typed calls for sources: a family's ICS links, the place search, and the site administrator's MET contact. */
@Injectable({ providedIn: 'root' })
export class SourcesApi {
  private readonly http = inject(HttpClient);

  /** @returns The family's sources. */
  list = (familyId: string): Promise<FamilySource[]> =>
    firstValueFrom(this.http.get<FamilySource[]>(`/api/families/${familyId}/sources`));

  /** @returns The new source's id. */
  add = (familyId: string, kind: SourceKind, name: string, url: string): Promise<{ id: string }> =>
    firstValueFrom(this.http.post<{ id: string }>(`/api/families/${familyId}/sources`, { kind, name, url }));

  /** Removes a source. */
  delete = (familyId: string, sourceId: string): Promise<void> =>
    firstValueFrom(this.http.delete<void>(`/api/families/${familyId}/sources/${sourceId}`));

  /** @returns Whether the site administrator has turned weather on. */
  status = (): Promise<{ weatherEnabled: boolean }> =>
    firstValueFrom(this.http.get<{ weatherEnabled: boolean }>('/api/sources/status'));

  /** @returns Places matching the text (at most eight). */
  places = (q: string): Promise<Place[]> =>
    firstValueFrom(this.http.get<Place[]>('/api/places', { params: new HttpParams().set('q', q) }));

  /** @returns The MET contact, or `null` while weather is off (site administrator only). */
  settings = (): Promise<{ metContact: string | null }> =>
    firstValueFrom(this.http.get<{ metContact: string | null }>('/api/admin/sources'));

  /** Saves the MET contact (site administrator only). */
  saveSettings = (metContact: string): Promise<void> =>
    firstValueFrom(this.http.put<void>('/api/admin/sources', { metContact }));
}
