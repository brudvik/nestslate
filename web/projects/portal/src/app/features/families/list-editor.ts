import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { Member } from '../../core/families/families-api';
import { errorKey } from '../../core/http/api-error';
import { FamilyListView, ListItemView, ListsApi } from '../../core/family/lists-api';

/**
 * One family list in the portal: add items (on task lists, perhaps for one member), tick them off, remove them, and
 * clear what is done. This is the only place items are ticked off; screens just show the list.
 */
@Component({
  selector: 'ns-list-editor',
  imports: [FormsModule, TranslocoDirective],
  template: `
    <ng-container *transloco="let t">
      <form class="add" (ngSubmit)="add()">
        <input id="list-item-text" name="text" [attr.aria-label]="t('lists.item')" maxlength="120" autocomplete="off" required [ngModel]="text()" (ngModelChange)="text.set($event)"
          [placeholder]="t(list().kind === 'Shopping' ? 'lists.shoppingPlaceholder' : 'lists.taskPlaceholder')" />
        @if (list().kind === 'Tasks') {
          <select id="list-item-who" name="who" [attr.aria-label]="t('lists.who')" [ngModel]="who()" (ngModelChange)="who.set($event)">
            <option value="">{{ t('lists.anyone') }}</option>
            @for (m of members(); track m.userId) { <option [value]="m.userId">{{ m.displayName }}</option> }
          </select>
        }
        <button class="ns-button" type="submit" [disabled]="busy() || !text().trim()">{{ t('lists.add') }}</button>
      </form>
      @if (error(); as key) { <p class="ns-error" role="alert">{{ t(key) }}</p> }
      @if (!list().items.length) {
        <p class="ns-empty">{{ t('lists.noItems') }}</p>
      }
      <ul class="ns-rows">
        @for (item of list().items; track item.id) {
          <li [class.done]="item.done">
            <label class="check">
              <input type="checkbox" [checked]="item.done" [disabled]="busy()" (change)="toggle(item)" />
              <span class="ns-row-text">
                <strong>{{ item.text }}</strong>
                @if (list().kind === 'Tasks') { <small>{{ item.assigneeName ?? t('lists.anyone') }}</small> }
              </span>
            </label>
            <button class="ns-button ghost small" type="button" [disabled]="busy()" [attr.aria-label]="t('lists.removeItem', { item: item.text })"
              (click)="remove(item)">{{ t('lists.remove') }}</button>
          </li>
        }
      </ul>
      @if (doneCount()) {
        <button class="ns-button ghost small clear" type="button" [disabled]="busy()" (click)="clearDone()">
          {{ t('lists.clearDone', { count: doneCount() }) }}
        </button>
      }
    </ng-container>
  `,
  styles: `
    :host { display: flex; flex-direction: column; gap: 12px; }
    .add { display: flex; gap: 8px; }
    .add input { flex: 1; }
    .add select { width: auto; max-width: 12rem; }
    .check { display: flex; align-items: center; gap: 12px; flex: 1; min-width: 0; margin: 0; font-weight: inherit; cursor: pointer; }
    .check input { width: 20px; height: 20px; min-height: 0; flex: none; accent-color: var(--ns-agenda); }
    li.done .ns-row-text { opacity: 0.55; }
    li.done strong { text-decoration: line-through; }
    .clear { align-self: flex-start; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListEditor {
  private readonly api = inject(ListsApi);

  /** The family. */
  readonly familyId = input.required<string>();

  /** The list. */
  readonly list = input.required<FamilyListView>();

  /** The family's members, to give tasks to. */
  readonly members = input<readonly Member[]>([]);

  /** Emitted after a change: the page loads the lists again. */
  readonly changed = output<void>();

  /** The new item's text. */
  protected readonly text = signal('');

  /** Whose the new task is, or empty for anyone. */
  protected readonly who = signal('');

  /** How many items are ticked off. */
  protected readonly doneCount = computed(() => this.list().items.filter((i) => i.done).length);

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Adds the item; the chosen member stays, so several tasks for one person go quickly. */
  protected add(): Promise<void> {
    return this.run(async () => {
      await this.api.addItem(this.familyId(), this.list().id, this.text().trim(), this.list().kind === 'Tasks' ? this.who() || null : null);
      this.text.set('');
    });
  }

  /**
   * Ticks an item off, or back on.
   * @param item The item.
   */
  protected toggle(item: ListItemView): Promise<void> {
    return this.run(() => this.api.setDone(this.familyId(), this.list().id, item.id, !item.done));
  }

  /**
   * Removes an item.
   * @param item The item.
   */
  protected remove(item: ListItemView): Promise<void> {
    return this.run(() => this.api.removeItem(this.familyId(), this.list().id, item.id));
  }

  /** Removes every ticked-off item. */
  protected clearDone(): Promise<void> {
    return this.run(() => this.api.clearDone(this.familyId(), this.list().id));
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await action();
      this.changed.emit();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
