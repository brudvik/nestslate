import { ChangeDetectionStrategy, Component, ElementRef, input, output, signal, viewChild } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { BOARD_COLUMNS, BOARD_ROWS, BoardWidget, Cells, ClockWidget, WidgetTile, fits } from 'widgets';

/** A drag in progress: which widget, move or resize, and where it started. */
interface Drag {
  /** The widget. */
  id: string;
  /** Moving the whole widget or resizing from the bottom-right corner. */
  mode: 'move' | 'resize';
  /** Pointer position at the start, in pixels. */
  startX: number;
  /** Pointer position at the start, in pixels. */
  startY: number;
  /** The widget's cells at the start. */
  from: Cells;
}

/**
 * Studio's canvas: the board at screen proportions (16:9) with its 12×8 grid. Widgets move by dragging and resize from
 * the corner, snapping to cells; a place that would overlap or leave the grid is simply not taken, so the layout is
 * always one the server accepts. Selection and exact positions are also reachable by keyboard in the inspector.
 */
@Component({
  selector: 'ns-studio-canvas',
  imports: [TranslocoDirective, ClockWidget, WidgetTile],
  templateUrl: './studio-canvas.html',
  styleUrl: './studio-canvas.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudioCanvas {
  /** The widgets. */
  readonly widgets = input.required<readonly BoardWidget[]>();

  /** The selected widget's id. */
  readonly selected = input<string | null>(null);

  /** The family's time zone, for the clock preview. */
  readonly timeZone = input<string | null>(null);

  /** Emitted when a widget is clicked. */
  readonly select = output<string | null>();

  /** Emitted when a drag ends on a new valid place. */
  readonly moved = output<{ id: string; cells: Cells }>();

  /** Where the widget being dragged is shown right now. */
  protected readonly preview = signal<{ id: string; cells: Cells } | null>(null);

  private readonly surface = viewChild.required<ElementRef<HTMLElement>>('surface');
  private drag: Drag | null = null;

  /** Grid lines, for the template. */
  protected readonly columns = BOARD_COLUMNS;

  /** Grid lines, for the template. */
  protected readonly rows = BOARD_ROWS;

  /**
   * Where a widget is drawn: its preview while dragged, else its stored place.
   * @param w The widget.
   * @returns Its cells.
   */
  protected cellsOf(w: BoardWidget): Cells {
    const p = this.preview();
    return p?.id === w.id ? p.cells : w;
  }

  /**
   * Starts moving or resizing.
   * @param event The pointer event.
   * @param w The widget.
   * @param mode Move or resize.
   */
  protected start(event: PointerEvent, w: BoardWidget, mode: Drag['mode']): void {
    event.stopPropagation();
    event.preventDefault();
    (event.target as HTMLElement).setPointerCapture(event.pointerId);
    this.select.emit(w.id);
    this.drag = { id: w.id, mode, startX: event.clientX, startY: event.clientY, from: { x: w.x, y: w.y, width: w.width, height: w.height } };
  }

  /**
   * Follows the pointer, snapping to cells and keeping only valid places.
   * @param event The pointer event.
   */
  protected move(event: PointerEvent): void {
    const drag = this.drag;
    if (!drag) return;
    const rect = this.surface().nativeElement.getBoundingClientRect();
    const dx = Math.round(((event.clientX - drag.startX) / rect.width) * BOARD_COLUMNS);
    const dy = Math.round(((event.clientY - drag.startY) / rect.height) * BOARD_ROWS);
    const f = drag.from;
    const cells = drag.mode === 'move'
      ? { ...f, x: f.x + dx, y: f.y + dy }
      : { ...f, width: f.width + dx, height: f.height + dy };
    const widget = this.widgets().find((w) => w.id === drag.id)!;
    const others = this.widgets().filter((w) => w.id !== drag.id);
    if (fits(widget.kind, cells, others)) this.preview.set({ id: drag.id, cells });
  }

  /** Ends the drag and reports the new place, if it changed. */
  protected end(): void {
    const p = this.preview();
    if (this.drag && p) this.moved.emit(p);
    this.drag = null;
    this.preview.set(null);
  }
}
