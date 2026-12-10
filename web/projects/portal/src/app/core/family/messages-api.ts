import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** A message on the family's screens, as the portal lists it. */
export interface FamilyMessageView {
  /** The message. */
  id: string;
  /** Its text. */
  text: string;
  /** Who posted it, or `null` when they have left the family. */
  authorName: string | null;
  /** When, UTC. */
  postedAtUtc: string;
  /** When it no longer holds (UTC), or `null` to keep it until removed. */
  expiresAtUtc: string | null;
  /** Whether the signed-in member may remove it. */
  canDelete: boolean;
}

/** Longest message, as the API allows. */
export const MAX_MESSAGE_LENGTH = 200;

/** Typed calls for the family's messages. */
@Injectable({ providedIn: 'root' })
export class MessagesApi {
  private readonly http = inject(HttpClient);

  /**
   * The family's messages, newest first.
   * @param familyId The family.
   * @returns The messages.
   */
  list(familyId: string): Promise<FamilyMessageView[]> {
    return firstValueFrom(this.http.get<FamilyMessageView[]>(`/api/families/${familyId}/messages`));
  }

  /**
   * Posts a message to the family's screens.
   * @param familyId The family.
   * @param text The message.
   * @param expiresAt When it no longer holds, or `null` to keep it until removed.
   * @returns When it is posted.
   */
  async post(familyId: string, text: string, expiresAt: Date | null = null): Promise<void> {
    await firstValueFrom(this.http.post(`/api/families/${familyId}/messages`, { text, expiresAtUtc: expiresAt?.toISOString() ?? null }));
  }

  /**
   * Removes a message.
   * @param familyId The family.
   * @param messageId The message.
   * @returns When it is removed.
   */
  async delete(familyId: string, messageId: string): Promise<void> {
    await firstValueFrom(this.http.delete(`/api/families/${familyId}/messages/${messageId}`));
  }
}
