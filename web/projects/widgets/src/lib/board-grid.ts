import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { BOARD_COLUMNS, BOARD_ROWS, BoardWidget } from './board-layout';
import { StackTile } from './stack-tile';
import { WidgetData } from './widget-data';
import { stacksOf } from './widget-stack';

/**
 * Draws a board: a 12×8 grid that fills its container, each place a {@link StackTile} (one widget, or a stack that
 * shows whichever has something to show). Used by NestSlate Display (full screen), drawn from {@link BoardGrid.data}.
 * Headings and notes use the host app's translation keys `widgets.*`.
 */
@Component({
  selector: 'nsw-board-grid',
  imports: [StackTile],
  template: `
    <div class="grid" [style.--cols]="columns" [style.--rows]="rows">
      @for (s of stacks(); track s[0].id) {
        <nsw-stack-tile [stack]="s" [data]="data()" [timeZone]="timeZone()" [locale]="locale()"
          [style.grid-column]="s[0].x + 1 + ' / span ' + s[0].width" [style.grid-row]="s[0].y + 1 + ' / span ' + s[0].height" />
      }
    </div>
  `,
  styles: `
    :host { display: block; height: 100%; }
    .grid { height: 100%; display: grid; gap: 1.2vmin; grid-template-columns: repeat(var(--cols), minmax(0, 1fr));
      grid-template-rows: repeat(var(--rows), minmax(0, 1fr)); }
    nsw-stack-tile { min-height: 0; min-width: 0; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardGrid {
  /** The widgets to draw. */
  readonly widgets = input.required<readonly BoardWidget[]>();

  /** Data for the widgets that use a source, by widget id. */
  readonly data = input<Readonly<Record<string, WidgetData>>>({});

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  /** Grid columns, for the template. */
  protected readonly columns = BOARD_COLUMNS;

  /** Grid rows, for the template. */
  protected readonly rows = BOARD_ROWS;

  /** The places on the board: widgets alone, or stacked on the same cells. */
  protected readonly stacks = computed(() => stacksOf(this.widgets()));

}
