import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** A planned dinner. */
export interface Meal {
  /** The day, `yyyy-MM-dd`. */
  date: string;
  /** The dinner. */
  text: string;
}

/** Typed calls for the family's dinner plan; any member reads and writes it. */
@Injectable({ providedIn: 'root' })
export class MealsApi {
  private readonly http = inject(HttpClient);

  /**
   * The dinners from one day to another.
   * @param familyId The family.
   * @param from The first day, `yyyy-MM-dd`.
   * @param to The last day, `yyyy-MM-dd`.
   * @returns The dinners.
   */
  list(familyId: string, from: string, to: string): Promise<Meal[]> {
    return firstValueFrom(this.http.get<Meal[]>(`/api/families/${familyId}/meals`, { params: { from, to } }));
  }

  /**
   * Sets or clears a day's dinner.
   * @param familyId The family.
   * @param date The day, `yyyy-MM-dd`.
   * @param text The dinner, or empty to clear.
   * @returns When saved.
   */
  async set(familyId: string, date: string, text: string): Promise<void> {
    await firstValueFrom(this.http.put(`/api/families/${familyId}/meals/${date}`, { text }));
  }
}
