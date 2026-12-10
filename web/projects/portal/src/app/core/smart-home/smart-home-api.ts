import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** The smart-home systems NestSlate talks to, as the API names them. */
export type SmartHomeProvider = 'Homey' | 'HomeAssistant';

/** Both systems, in the order the page shows them. */
export const SMART_HOME_PROVIDERS: readonly SmartHomeProvider[] = ['Homey', 'HomeAssistant'];

/** A family's connection; the key is never sent back. */
export interface SmartHomeConnection {
  /** The system. */
  provider: SmartHomeProvider;
  /** Where it answers. */
  baseUrl: string;
  /** When it was set up last, UTC. */
  updatedAtUtc: string;
}

/** Something a smart-home widget can show, for Studio's picker. */
export interface SmartHomeChoice {
  /** The reference to store in the widget. */
  ref: string;
  /** The name. */
  name: string;
  /** The room, if known. */
  zone: string | null;
  /** The kind: `switch`, `light`, `sensor`, `binary`, `lock` or `other`. */
  kind: string;
  /** Whether an allowed screen may switch it. */
  switchable: boolean;
}

/** Typed calls for the family's smart-home connections. */
@Injectable({ providedIn: 'root' })
export class SmartHomeApi {
  private readonly http = inject(HttpClient);

  /**
   * The family's connections.
   * @param familyId The family.
   * @returns The connections.
   */
  list(familyId: string): Promise<SmartHomeConnection[]> {
    return firstValueFrom(this.http.get<SmartHomeConnection[]>(`/api/families/${familyId}/smarthome`));
  }

  /**
   * Everything the family's systems offer, asked live.
   * @param familyId The family.
   * @returns The choices.
   */
  entities(familyId: string): Promise<SmartHomeChoice[]> {
    return firstValueFrom(this.http.get<SmartHomeChoice[]>(`/api/families/${familyId}/smarthome/entities`));
  }

  /**
   * Connects a system, or changes the connection; the server tries it before saving.
   * @param familyId The family.
   * @param provider The system.
   * @param baseUrl Where it answers.
   * @param token The key, or `null` to keep the one saved.
   * @returns When saved.
   */
  async configure(familyId: string, provider: SmartHomeProvider, baseUrl: string, token: string | null): Promise<void> {
    await firstValueFrom(this.http.put(`/api/families/${familyId}/smarthome/${provider}`, { baseUrl, token }));
  }

  /**
   * Removes a connection.
   * @param familyId The family.
   * @param provider The system.
   * @returns When removed.
   */
  async remove(familyId: string, provider: SmartHomeProvider): Promise<void> {
    await firstValueFrom(this.http.delete(`/api/families/${familyId}/smarthome/${provider}`));
  }

  /**
   * Starts an Athom sign-in for a Homey without local API keys. The server keeps what was entered in a short-lived,
   * encrypted cookie; the page then goes to the address returned.
   * @param familyId The family.
   * @param login The Homey's address, the API client and the callback registered on it.
   * @param login.baseUrl The Homey's address on the home network.
   * @param login.clientId The API client.
   * @param login.clientSecret Its secret.
   * @param login.redirectUri The callback.
   * @returns Where to sign in.
   */
  async startHomeyLogin(familyId: string, login: { baseUrl: string; clientId: string; clientSecret: string; redirectUri: string }): Promise<string> {
    return (await firstValueFrom(this.http.post<{ url: string }>(`/api/families/${familyId}/smarthome/homey/login`, login))).url;
  }

  /**
   * Finishes an Athom sign-in with what Athom sent back to the callback page.
   * @param code The code.
   * @param state The state.
   * @returns The family the Homey was connected to.
   */
  async finishHomeyLogin(code: string, state: string): Promise<string> {
    return (await firstValueFrom(this.http.post<{ familyId: string }>('/api/smarthome/homey/finish', { code, state }))).familyId;
  }
}

/** The page Athom sends the administrator back to; register this on the API client in Homey Developer Tools. */
export const HOMEY_CALLBACK_PATH = '/smarthome/homey/callback';
