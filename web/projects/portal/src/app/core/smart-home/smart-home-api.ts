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
}
