import { Injectable, inject, signal } from '@angular/core';
import { FamiliesApi, FamilySummary } from './families-api';

const LAST_FAMILY = 'nestslate.lastFamily';

/**
 * The signed-in person's families, shared by the side menu and the pages that change them (create, leave), so the
 * menu is always current. Also remembers the family last worked in, which the start page opens.
 */
@Injectable({ providedIn: 'root' })
export class FamilyDirectory {
  private readonly api = inject(FamiliesApi);

  /** My families; empty until loaded. */
  readonly families = signal<FamilySummary[]>([]);

  /** Whether the list has loaded once. */
  readonly loaded = signal(false);

  /** Loads (or reloads) the list. */
  async load(): Promise<void> {
    this.families.set(await this.api.list());
    this.loaded.set(true);
  }

  /** Forgets the list, at sign-out. */
  clear(): void {
    this.families.set([]);
    this.loaded.set(false);
  }

  /**
   * Remembers the family being worked in.
   * @param id The family.
   */
  remember(id: string): void {
    try {
      localStorage.setItem(LAST_FAMILY, id);
    } catch {
      // Storage can be off; then the start page opens the first family.
    }
  }

  /**
   * The family to open: the one last worked in if it is still mine, otherwise the first.
   * @returns The family, or `null` when I have none.
   */
  preferred(): FamilySummary | null {
    let last: string | null = null;
    try {
      last = localStorage.getItem(LAST_FAMILY);
    } catch {
      last = null;
    }
    const families = this.families();
    return families.find((f) => f.id === last) ?? families[0] ?? null;
  }
}
