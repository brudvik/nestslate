import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { FamilyListView, ListKind, ListsApi } from '../../core/family/lists-api';
import { PageHeader } from '../../shared/page-header';
import { FamilyContext } from './family-context';
import { ListEditor } from './list-editor';

/**
 * The family's shopping and task lists. Everyone picks a list and adds, ticks off and removes items here (the screens
 * only show them); administrators also create and delete lists.
 */
@Component({
  selector: 'ns-family-lists',
  imports: [FormsModule, TranslocoDirective, PageHeader, ListEditor],
  template: `
    <section class="ns-view" *transloco="let t">
      <ns-page-header [heading]="t('nav.lists')" [context]="context.name()" />
      <div class="ns-view-body">
        <div class="fill" [class.ns-split]="context.isAdmin()">
          <section class="ns-panel">
            <header class="ns-panel-head">
              <h2>{{ t('lists.title', { count: lists().length }) }}</h2>
            </header>
            <div class="ns-panel-body body">
              @if (loaded() && !lists().length) {
                <p class="ns-empty">{{ t(context.isAdmin() ? 'lists.noneAdmin' : 'lists.none') }}</p>
              }
              @if (lists().length) {
                <div class="tabs" role="tablist">
                  @for (l of lists(); track l.id) {
                    <button type="button" role="tab" class="tab" [class.active]="l.id === current()?.id" [attr.aria-selected]="l.id === current()?.id"
                      (click)="selected.set(l.id)">
                      {{ l.kind === 'Shopping' ? '🛒' : '✅' }} {{ l.name }}
                      <small>{{ left(l) }}</small>
                    </button>
                  }
                </div>
              }
              @if (current(); as list) {
                <ns-list-editor [familyId]="context.id()" [list]="list" [members]="context.family()?.members ?? []" (changed)="load()" />
                @if (context.isAdmin()) {
                  <button class="ns-button danger small delete" type="button" [disabled]="busy()" (click)="remove(list)">{{ t('lists.delete') }}</button>
                }
              }
            </div>
          </section>
          @if (context.isAdmin()) {
            <section class="ns-panel">
              <header class="ns-panel-head"><h2>{{ t('lists.createTitle') }}</h2></header>
              <form class="ns-panel-body ns-form" (ngSubmit)="create()">
                <div>
                  <label for="list-kind">{{ t('lists.kind') }}</label>
                  <select id="list-kind" name="kind" [ngModel]="kind()" (ngModelChange)="kind.set($event)">
                    <option value="Shopping">{{ t('lists.shopping') }}</option>
                    <option value="Tasks">{{ t('lists.tasks') }}</option>
                  </select>
                </div>
                <div>
                  <label for="list-name">{{ t('lists.name') }}</label>
                  <input id="list-name" name="name" maxlength="80" required [ngModel]="name()" (ngModelChange)="name.set($event)"
                    [placeholder]="t(kind() === 'Shopping' ? 'lists.shoppingNamePlaceholder' : 'lists.tasksNamePlaceholder')" />
                </div>
                <p class="ns-hint">{{ t(kind() === 'Shopping' ? 'lists.shoppingHint' : 'lists.tasksHint') }}</p>
                <button class="ns-button" type="submit" [disabled]="busy() || !name().trim()">{{ t('lists.create') }}</button>
                @if (error(); as key) { <p class="ns-error" role="alert">{{ t(key) }}</p> }
              </form>
            </section>
          } @else if (error(); as key) {
            <p class="ns-error" role="alert">{{ t(key) }}</p>
          }
        </div>
      </div>
    </section>
  `,
  styles: `
    :host { display: contents; }
    .fill { height: 100%; }
    .fill:not(.ns-split) { display: flex; flex-direction: column; }
    .body { flex: 1; min-height: 0; overflow-y: auto; display: flex; flex-direction: column; gap: 16px; }
    .tabs { display: flex; flex-wrap: wrap; gap: 8px; }
    .tab { display: inline-flex; align-items: baseline; gap: 6px; min-height: 36px; padding: 6px 12px; border: 1px solid var(--ns-line);
      border-radius: 999px; background: var(--ns-bg); color: var(--ns-ink); font: inherit; font-size: 14px; cursor: pointer; }
    .tab small { color: var(--ns-muted); }
    .tab.active { border-color: var(--ns-agenda); box-shadow: inset 0 0 0 1px var(--ns-agenda); }
    .delete { align-self: flex-start; margin-top: auto; }
    form .ns-button { align-self: flex-start; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyLists implements OnInit {
  private readonly api = inject(ListsApi);

  /** The family, read by the template. */
  protected readonly context = inject(FamilyContext);

  /** The lists. */
  protected readonly lists = signal<FamilyListView[]>([]);

  /** Whether the lists have loaded once. */
  protected readonly loaded = signal(false);

  /** The chosen list's id. */
  protected readonly selected = signal<string | null>(null);

  /** The chosen list, or the first. */
  protected readonly current = computed(() => this.lists().find((l) => l.id === this.selected()) ?? this.lists().at(0) ?? null);

  /** Kind for a new list. */
  protected readonly kind = signal<ListKind>('Shopping');

  /** Name for a new list. */
  protected readonly name = signal('');

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads the lists. */
  ngOnInit(): Promise<void> {
    return this.run(() => this.load());
  }

  /** Loads the lists again, keeping the chosen one. */
  async load(): Promise<void> {
    this.lists.set(await this.api.list(this.context.id()));
    this.loaded.set(true);
  }

  /**
   * How far a list has come, for its tab: «3/5».
   * @param list The list.
   * @returns The count.
   */
  protected left(list: FamilyListView): string {
    return `${list.items.filter((i) => i.done).length}/${list.items.length}`;
  }

  /** Creates a list and opens it. */
  protected create(): Promise<void> {
    return this.run(async () => {
      const id = await this.api.create(this.context.id(), this.kind(), this.name().trim());
      this.name.set('');
      await this.load();
      this.selected.set(id);
    });
  }

  /**
   * Deletes a list with its items.
   * @param list The list.
   */
  protected remove(list: FamilyListView): Promise<void> {
    return this.run(async () => {
      await this.api.delete(this.context.id(), list.id);
      this.selected.set(null);
      await this.load();
    });
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await action();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
