import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { ShoppingData } from './family-data';

/**
 * The shopping widget: what is left on a family shopping list, so whoever passes the shop knows. Items are ticked off
 * in the portal; the screen only shows. Wide tiles flow the items into columns; a one-row tile shows the count and
 * the first few.
 */
@Component({
  selector: 'nsw-shopping-widget',
  imports: [TranslocoPipe],
  template: `
    @let d = data();
    <div class="head">
      <span class="name">{{ d.name }}</span>
      <span class="left">{{ 'widgets.itemsLeft' | transloco: { count: d.remaining } }}</span>
    </div>
    @if (d.remaining === 0) {
      <p class="empty">{{ 'widgets.allBought' | transloco }}</p>
    } @else if (height() === 1) {
      <p class="line">{{ d.items.join(' · ') }}</p>
    } @else {
      <ul [style.column-count]="columns()">
        @for (item of d.items; track $index) { <li>{{ item }}</li> }
      </ul>
    }
  `,
  styles: `
    :host { display: flex; flex-direction: column; gap: 0.5em; height: 100%; overflow: hidden; container-type: size; }
    .head { display: flex; justify-content: space-between; align-items: baseline; gap: 0.6em; }
    .name { font-weight: 700; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .left { flex: none; font-size: 0.85em; font-weight: 700; color: var(--ns-agenda); }
    ul { list-style: none; margin: 0; padding: 0; column-gap: 1.4em; overflow: hidden; }
    li { break-inside: avoid; padding: 0.15em 0 0.15em 1em; position: relative; line-height: 1.25; }
    li::before { content: ''; position: absolute; left: 0; top: 0.55em; width: 0.45em; height: 0.45em; border-radius: 50%;
      border: 2px solid color-mix(in srgb, var(--ns-agenda) 80%, transparent); }
    .line { margin: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .empty { margin: 0; opacity: 0.7; }
    :host(.compact) { justify-content: center; gap: 0.2em; }
  `,
  host: { '[class.compact]': 'height() === 1' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShoppingWidget {
  /** The list. */
  readonly data = input.required<ShoppingData>();

  /** Tile width in columns: wide tiles get more columns of items. */
  readonly width = input(3);

  /** Tile height in rows. */
  readonly height = input(2);

  /** Columns of items: one per three grid columns. */
  protected readonly columns = computed(() => Math.max(1, Math.floor(this.width() / 3)));
}
