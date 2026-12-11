import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** What a family source feeds. */
export type SourceKind = 'Calendar' | 'Waste' | 'Feed';

/** A family's ICS source. The link itself never comes back from the server, only its host. */
export interface FamilySource {
  /** The source. */
  id: string;
  /** Calendar, waste collection or news feed. */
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

/** A stop from Entur, for the transit widget. */
export interface Stop {
  /** National stop id, `NSR:StopPlace:…`. */
  id: string;
  /** Its name. */
  name: string;
  /** Its municipality. */
  locality: string | null;
  /** Kinds of stop, for example `onstreetBus` or `railStation`. */
  modes: string[];
}

/** An address from Kartverket's address register, with what Min Renovasjon needs to find it. */
export interface Address {
  /** The address as written, for example `Storgata 12B`. */
  text: string;
  /** Postnummer and poststed. */
  postalPlace: string;
  /** Kommunenummer. */
  municipality: string;
  /** Adressenavn. */
  streetName: string;
  /** Adressekode. */
  streetCode: number;
  /** Husnummer. */
  houseNumber: number;
}

/** What the site administrator has turned on; families see only these yes/no answers. */
export interface SourceStatus {
  /** MET contact set. */
  weatherEnabled: boolean;
  /** Entur client name set. */
  transitEnabled: boolean;
  /** Min Renovasjon key set. */
  wasteEnabled: boolean;
}

/** The rates for strømstøtte and Norgespris, NOK per kWh without VAT. */
export interface PowerRatesSettings {
  /** Strømstøtte threshold. */
  supportThresholdNok: number;
  /** Share above the threshold the state pays, 0–100. */
  supportPercent: number;
  /** Norgespris. */
  norgesprisNok: number;
}

/** The platform-wide source settings. */
export interface SourceSettings {
  /** The MET contact, or `null` while weather is off. */
  metContact: string | null;
  /** The Entur client name, or `null` while transit is off. */
  enturClientName: string | null;
  /** The rates for strømstøtte and Norgespris; sent by the server, ignored when saving. */
  power?: PowerRatesSettings;
  /** Whether a Min Renovasjon key is set; the key itself never comes back. */
  wasteKeySet?: boolean;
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

  /** @returns The new source's id; adds a Min Renovasjon address as a waste source. */
  addWasteAddress = (familyId: string, name: string, a: Address): Promise<{ id: string }> =>
    firstValueFrom(this.http.post<{ id: string }>(`/api/families/${familyId}/sources/min-renovasjon`, {
      name, municipality: a.municipality, streetName: a.streetName, streetCode: a.streetCode, houseNumber: a.houseNumber,
    }));

  /** @returns Whether the site administrator has turned weather, transit and Min Renovasjon on. */
  status = (): Promise<SourceStatus> => firstValueFrom(this.http.get<SourceStatus>('/api/sources/status'));

  /** @returns Addresses matching the text (at most eight), for Min Renovasjon. */
  addresses = (q: string): Promise<Address[]> =>
    firstValueFrom(this.http.get<Address[]>('/api/addresses', { params: new HttpParams().set('q', q) }));

  /** @returns Stops matching the text (at most eight). */
  stops = (q: string): Promise<Stop[]> =>
    firstValueFrom(this.http.get<Stop[]>('/api/stops', { params: new HttpParams().set('q', q) }));

  /** @returns Places matching the text (at most eight). */
  places = (q: string): Promise<Place[]> =>
    firstValueFrom(this.http.get<Place[]>('/api/places', { params: new HttpParams().set('q', q) }));

  /** @returns The MET contact and Entur client name (site administrator only). */
  settings = (): Promise<SourceSettings> => firstValueFrom(this.http.get<SourceSettings>('/api/admin/sources'));

  /** Saves the MET contact and Entur client name; empty turns one off (site administrator only). */
  saveSettings = (settings: SourceSettings): Promise<void> => firstValueFrom(this.http.put<void>('/api/admin/sources', settings));

  /** Saves the rates for strømstøtte and Norgespris (site administrator only). */
  savePowerRates = (rates: PowerRatesSettings): Promise<void> => firstValueFrom(this.http.put<void>('/api/admin/sources/power-rates', rates));

  /** Sets the Min Renovasjon key from Norkart; empty clears it (site administrator only). */
  saveWasteKey = (key: string): Promise<void> => firstValueFrom(this.http.put<void>('/api/admin/sources/waste-key', { key }));
}
