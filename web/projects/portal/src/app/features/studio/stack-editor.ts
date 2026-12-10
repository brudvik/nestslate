import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { BOARD_KINDS, BoardKind, BoardWidget, MAX_STACK, WIDGET_ACCENT, stackableKinds } from 'widgets';

/**
 * The stack the selected widget is in, in Studio's inspector: its cards in priority order (pick one to edit it, move
 * it up or down), and a way to put another card on the same place. A screen shows whichever card has something to
 * show, taking turns when several have; cards that always have something (clock, weather) are the fallback.
 */
@Component({
  selector: 'ns-stack-editor',
  imports: [FormsModule, TranslocoDirective],
  template: `
    <section class="stack" *transloco="let t">
      <h3>{{ t('studio.stack.title') }}</h3>
      @if (stack().length > 1) {
        <ol>
          @for (w of stack(); track w.id; let i = $index, first = $first, last = $last) {
            <li [class.current]="w.id === selected()" [style.--accent]="accent[w.kind]">
              <button type="button" class="pick" [attr.aria-pressed]="w.id === selected()" (click)="pick.emit(w.id)">
                <span class="swatch" aria-hidden="true"></span>{{ i + 1 }}. {{ t('widgets.' + w.kind) }}
              </button>
              <button type="button" class="ns-button ghost small" [disabled]="first" [attr.aria-label]="t('studio.stack.up')" (click)="move(i, -1)">↑</button>
              <button type="button" class="ns-button ghost small" [disabled]="last" [attr.aria-label]="t('studio.stack.down')" (click)="move(i, 1)">↓</button>
            </li>
          }
        </ol>
        <p class="hint">{{ t('studio.stack.rules') }}</p>
      } @else {
        <p class="hint">{{ t('studio.stack.intro') }}</p>
      }
      @if (addable().length) {
        <label for="stack-add">{{ t('studio.stack.add') }}</label>
        <select id="stack-add" [ngModel]="''" (ngModelChange)="$event && added.emit($event)">
          <option value="">{{ t('studio.stack.choose') }}</option>
          @for (k of addable(); track k) { <option [value]="k">{{ t('widgets.' + k) }}</option> }
        </select>
      } @else if (stack().length >= max) {
        <p class="hint">{{ t('studio.stack.full', { max }) }}</p>
      }
    </section>
  `,
  styles: `
    .stack { display: flex; flex-direction: column; gap: 8px; padding-top: 12px; border-top: 1px solid var(--ns-line); }
    h3 { margin: 0; font-size: 12px; font-weight: 700; letter-spacing: 0.06em; text-transform: uppercase; color: var(--ns-muted); }
    ol { list-style: none; margin: 0; padding: 0; display: grid; gap: 4px; }
    li { display: flex; align-items: center; gap: 4px; }
    .pick { flex: 1; display: flex; align-items: center; gap: 8px; min-height: 32px; padding: 4px 8px; border: 1px solid var(--ns-line);
      border-radius: var(--ns-radius-small); background: var(--ns-bg); color: var(--ns-ink); font: inherit; font-size: 14px; text-align: left; cursor: pointer; }
    li.current .pick { border-color: var(--accent); box-shadow: inset 0 0 0 1px var(--accent); }
    .swatch { width: 10px; height: 10px; border-radius: 3px; background: var(--accent); }
    .hint { margin: 0; font-size: 13px; color: var(--ns-muted); }
    label { margin: 4px 0 0; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StackEditor {
  /** The stack, highest priority first; one card when the widget stands alone. */
  readonly stack = input.required<readonly BoardWidget[]>();

  /** The selected card. */
  readonly selected = input<string | null>(null);

  /** Emitted to select another card of the stack. */
  readonly pick = output<string>();

  /** Emitted with the stack's card ids in their new order. */
  readonly reorder = output<string[]>();

  /** Emitted with the kind of card to put on the stack. */
  readonly added = output<BoardKind>();

  /** Most cards in a stack. */
  protected readonly max = MAX_STACK;

  /** Each kind's colour. */
  protected readonly accent = WIDGET_ACCENT;

  /** The kinds that fit on this place while the stack has room. */
  protected readonly addable = computed(() => {
    const first = this.stack()[0];
    return first ? stackableKinds(BOARD_KINDS, first, this.stack().length) : [];
  });

  /**
   * Moves a card up or down in priority.
   * @param index Its place.
   * @param step -1 for up, 1 for down.
   */
  protected move(index: number, step: number): void {
    const ids = this.stack().map((w) => w.id);
    [ids[index], ids[index + step]] = [ids[index + step], ids[index]];
    this.reorder.emit(ids);
  }
}
