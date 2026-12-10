import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { BOARD_COLUMNS, BOARD_ROWS, BoardWidget, WIDGET_ACCENT } from 'widgets';

/**
 * A board in miniature: its widgets as blocks in their own colours on the night background, at screen proportions.
 * Decorative; the card it sits on names the board and counts its widgets.
 */
@Component({
  selector: 'ns-board-preview',
  template: `
    <div class="mini" aria-hidden="true">
      @for (w of widgets(); track w.id) {
        <span [style.left.%]="(w.x / columns) * 100" [style.top.%]="(w.y / rows) * 100"
          [style.width.%]="(w.width / columns) * 100" [style.height.%]="(w.height / rows) * 100"
          [style.--accent]="accent[w.kind]"></span>
      }
    </div>
  `,
  styles: `
    .mini { position: relative; aspect-ratio: 16 / 9; border-radius: var(--ns-radius-small); background: var(--ns-night); overflow: hidden; }
    span { position: absolute; box-sizing: border-box; border: 3px solid var(--ns-night); border-radius: 8px;
      background: color-mix(in srgb, var(--accent) 55%, var(--ns-night));
      box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--ns-dark-text) 22%, transparent); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardPreview {
  /** The board's widgets. */
  readonly widgets = input<readonly BoardWidget[]>([]);

  /** Grid width in cells. */
  protected readonly columns = BOARD_COLUMNS;

  /** Grid height in cells. */
  protected readonly rows = BOARD_ROWS;

  /** Each kind's colour. */
  protected readonly accent = WIDGET_ACCENT;
}
