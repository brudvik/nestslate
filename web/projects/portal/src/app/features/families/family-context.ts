import { Injectable, computed, inject, signal } from '@angular/core';
import { FamiliesApi, FamilyDetails } from '../../core/families/families-api';

/**
 * The family being worked in, shared by its views (boards, screens, sources, members). Provided by
 * {@link FamilyPage}, so each family gets its own and a view never sees another family's data.
 */
@Injectable()
export class FamilyContext {
  private readonly api = inject(FamiliesApi);

  /** The family's id. */
  readonly id = signal('');

  /** The family; `null` while loading. */
  readonly family = signal<FamilyDetails | null>(null);

  /** Whether I administer it. */
  readonly isAdmin = computed(() => this.family()?.myRole === 'Admin');

  /** The family's name, or an empty string while loading. */
  readonly name = computed(() => this.family()?.name ?? '');

  /**
   * Opens a family.
   * @param id The family.
   */
  async open(id: string): Promise<void> {
    if (this.id() !== id) this.family.set(null);
    this.id.set(id);
    await this.reload();
  }

  /** Loads the family again, for example after a member was invited. */
  async reload(): Promise<void> {
    this.family.set(await this.api.get(this.id()));
  }
}
