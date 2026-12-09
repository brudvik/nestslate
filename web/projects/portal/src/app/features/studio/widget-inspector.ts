import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { BOARD_COLUMNS, BOARD_ROWS, BoardWidget, Cells, MIN_SIZE, fits } from 'widgets';

/**
 * Settings for the selected widget: exact position and size (the keyboard way to do what dragging does), the widget's
 * own options, and removing it. A position that would overlap or leave the grid is refused with a message.
 */
@Component({
  selector: 'ns-widget-inspector',
  imports: [FormsModule, TranslocoDirective],
  templateUrl: './widget-inspector.html',
  styleUrl: './widget-inspector.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WidgetInspector {
  /** The selected widget. */
  readonly widget = input.required<BoardWidget>();

  /** The other widgets, to check for overlap. */
  readonly others = input.required<readonly BoardWidget[]>();

  /** Emitted with the changed widget. */
  readonly changed = output<BoardWidget>();

  /** Emitted to remove the widget. */
  readonly removed = output<string>();

  /** Whether the last position typed was refused. */
  protected readonly refused = signal(false);

  /** Grid size, for the inputs' limits. */
  protected readonly columns = BOARD_COLUMNS;

  /** Grid size, for the inputs' limits. */
  protected readonly rows = BOARD_ROWS;

  /** @returns The minimum size of the selected widget's kind. */
  protected min() {
    return MIN_SIZE[this.widget().kind];
  }

  /**
   * Applies one typed position or size value. Columns and rows are shown from 1, stored from 0.
   * @param field Which value.
   * @param value What was typed.
   */
  protected place(field: keyof Cells, value: number | string): void {
    const n = Number(value);
    if (!Number.isInteger(n)) return;
    const w = this.widget();
    const cells: Cells = { x: w.x, y: w.y, width: w.width, height: w.height, [field]: field === 'x' || field === 'y' ? n - 1 : n };
    const ok = fits(w.kind, cells, this.others());
    this.refused.set(!ok);
    if (ok) this.changed.emit({ ...w, ...cells });
  }

  /**
   * Changes one of the widget's own settings.
   * @param key The setting.
   * @param value Its new value.
   */
  protected setting(key: string, value: unknown): void {
    const w = this.widget();
    this.changed.emit({ ...w, settings: { ...w.settings, [key]: value } });
  }
}
