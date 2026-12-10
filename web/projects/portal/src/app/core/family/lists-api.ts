import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** What a list is for. */
export type ListKind = 'Shopping' | 'Tasks';

/** An item on a list. */
export interface ListItemView {
  /** The item. */
  id: string;
  /** What to buy or do. */
  text: string;
  /** Whose task it is, or `null`. */
  assigneeId: string | null;
  /** Their name, or `null`. */
  assigneeName: string | null;
  /** Bought or done. */
  done: boolean;
}

/** A family list with its items. */
export interface FamilyListView {
  /** The list. */
  id: string;
  /** Shopping or tasks. */
  kind: ListKind;
  /** Its name. */
  name: string;
  /** Its items, in the order added. */
  items: ListItemView[];
}

/** Typed calls for the family's shopping and task lists. */
@Injectable({ providedIn: 'root' })
export class ListsApi {
  private readonly http = inject(HttpClient);

  /**
   * The family's lists with their items.
   * @param familyId The family.
   * @returns The lists.
   */
  list(familyId: string): Promise<FamilyListView[]> {
    return firstValueFrom(this.http.get<FamilyListView[]>(this.base(familyId)));
  }

  /**
   * Creates a list (administrators).
   * @param familyId The family.
   * @param kind Shopping or tasks.
   * @param name Its name.
   * @returns The new list's id.
   */
  async create(familyId: string, kind: ListKind, name: string): Promise<string> {
    return (await firstValueFrom(this.http.post<{ id: string }>(this.base(familyId), { kind, name }))).id;
  }

  /**
   * Deletes a list and its items (administrators).
   * @param familyId The family.
   * @param listId The list.
   * @returns When it is deleted.
   */
  async delete(familyId: string, listId: string): Promise<void> {
    await firstValueFrom(this.http.delete(`${this.base(familyId)}/${listId}`));
  }

  /**
   * Adds an item.
   * @param familyId The family.
   * @param listId The list.
   * @param text What to buy or do.
   * @param assigneeId Whose task it is (task lists), or `null`.
   * @returns When it is added.
   */
  async addItem(familyId: string, listId: string, text: string, assigneeId: string | null): Promise<void> {
    await firstValueFrom(this.http.post(`${this.base(familyId)}/${listId}/items`, { text, assigneeId }));
  }

  /**
   * Ticks an item off, or back on.
   * @param familyId The family.
   * @param listId The list.
   * @param itemId The item.
   * @param done Bought or done.
   * @returns When it is saved.
   */
  async setDone(familyId: string, listId: string, itemId: string, done: boolean): Promise<void> {
    await firstValueFrom(this.http.put(`${this.base(familyId)}/${listId}/items/${itemId}/done`, { done }));
  }

  /**
   * Removes an item.
   * @param familyId The family.
   * @param listId The list.
   * @param itemId The item.
   * @returns When it is removed.
   */
  async removeItem(familyId: string, listId: string, itemId: string): Promise<void> {
    await firstValueFrom(this.http.delete(`${this.base(familyId)}/${listId}/items/${itemId}`));
  }

  /**
   * Removes every ticked-off item.
   * @param familyId The family.
   * @param listId The list.
   * @returns When it is done.
   */
  async clearDone(familyId: string, listId: string): Promise<void> {
    await firstValueFrom(this.http.post(`${this.base(familyId)}/${listId}/clear-done`, {}));
  }

  private base(familyId: string): string {
    return `/api/families/${familyId}/lists`;
  }
}
