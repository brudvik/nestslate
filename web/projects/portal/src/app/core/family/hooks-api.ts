import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** A webhook as the portal lists it; its token is shown only when made. */
export interface MessageHookView {
  /** The webhook. */
  id: string;
  /** Its name, shown as the author of its messages. */
  name: string;
  /** When it was made, UTC. */
  createdAtUtc: string;
  /** When it last posted, UTC, or `null`. */
  lastUsedAtUtc: string | null;
}

/** Typed calls for the family's message webhooks (administrators only). */
@Injectable({ providedIn: 'root' })
export class HooksApi {
  private readonly http = inject(HttpClient);

  /**
   * The family's webhooks.
   * @param familyId The family.
   * @returns The webhooks.
   */
  list(familyId: string): Promise<MessageHookView[]> {
    return firstValueFrom(this.http.get<MessageHookView[]>(`/api/families/${familyId}/hooks`));
  }

  /**
   * Makes a webhook.
   * @param familyId The family.
   * @param name Its name.
   * @returns Its id and its token, which is never shown again.
   */
  create(familyId: string, name: string): Promise<{ id: string; token: string }> {
    return firstValueFrom(this.http.post<{ id: string; token: string }>(`/api/families/${familyId}/hooks`, { name }));
  }

  /**
   * Removes a webhook; its address stops working at once.
   * @param familyId The family.
   * @param hookId The webhook.
   * @returns When removed.
   */
  async remove(familyId: string, hookId: string): Promise<void> {
    await firstValueFrom(this.http.delete(`/api/families/${familyId}/hooks/${hookId}`));
  }
}
