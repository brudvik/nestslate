import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { BOARD_COLUMNS, BOARD_ROWS, BoardWidget } from './board-layout';
import { WidgetContent } from './widget-content';
import { WidgetData } from './widget-data';
import { WidgetTile } from './widget-tile';

/**
 * Draws a board: a 12×8 grid that fills its container, each widget in its tile. Used by NestSlate Display (full
 * screen). Each tile's content is a {@link WidgetContent}, drawn from {@link BoardGrid.data}. Headings and notes use
 * the host app's translation keys `widgets.*`.
 */
@Component({
  selector: 'nsw-board-grid',
  imports: [TranslocoDirective, WidgetContent, WidgetTile],
  template: `
    <div class="grid" [style.--cols]="columns" [style.--rows]="rows" *transloco="let t">
      @for (w of widgets(); track w.id) {
        <nsw-widget-tile [kind]="w.kind" [heading]="w.kind === 'clock' ? '' : t('widgets.' + w.kind)" [compact]="w.height === 1"
          [style.grid-column]="w.x + 1 + ' / span ' + w.width" [style.grid-row]="w.y + 1 + ' / span ' + w.height">
          <nsw-widget-content [widget]="w" [data]="data()[w.id]" [timeZone]="timeZone()" [locale]="locale()" />
        </nsw-widget-tile>
      }
    </div>
  `,
  styles: `
    :host { display: block; height: 100%; }
    .grid { height: 100%; display: grid; gap: 1.2vmin; grid-template-columns: repeat(var(--cols), minmax(0, 1fr));
      grid-template-rows: repeat(var(--rows), minmax(0, 1fr)); }
    nsw-widget-tile { min-height: 0; min-width: 0; }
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

}
