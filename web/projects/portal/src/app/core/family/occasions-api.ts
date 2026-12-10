import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** Birthday (every year) or countdown (one date). */
export type OccasionKind = 'Birthday' | 'Countdown';

/** A birthday or countdown, as the API stores it. */
export interface Occasion {
  /** The occasion. */
  id: string;
  /** Birthday or countdown. */
  kind: OccasionKind;
  /** Whose birthday, or what is coming. */
  name: string;
  /** Month, 1–12. */
  month: number;
  /** Day of the month. */
  day: number;
  /** Birth year or the countdown's year. */
  year: number | null;
}

/** A new occasion. */
export type NewOccasion = Omit<Occasion, 'id'>;

/** Typed calls for the family's birthdays and countdowns. */
@Injectable({ providedIn: 'root' })
export class OccasionsApi {
  private readonly http = inject(HttpClient);

  /**
   * The family's occasions in calendar order.
   * @param familyId The family.
   * @returns The occasions.
   */
  list(familyId: string): Promise<Occasion[]> {
    return firstValueFrom(this.http.get<Occasion[]>(`/api/families/${familyId}/occasions`));
  }

  /**
   * Adds an occasion (administrators).
   * @param familyId The family.
   * @param occasion The occasion.
   * @returns When it is added.
   */
  async add(familyId: string, occasion: NewOccasion): Promise<void> {
    await firstValueFrom(this.http.post(`/api/families/${familyId}/occasions`, occasion));
  }

  /**
   * Removes an occasion (administrators).
   * @param familyId The family.
   * @param occasionId The occasion.
   * @returns When it is removed.
   */
  async delete(familyId: string, occasionId: string): Promise<void> {
    await firstValueFrom(this.http.delete(`/api/families/${familyId}/occasions/${occasionId}`));
  }
}
