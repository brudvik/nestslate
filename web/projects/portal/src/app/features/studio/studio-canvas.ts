import { ChangeDetectionStrategy, Component, ElementRef, computed, input, output, signal, viewChild } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import {
  BOARD_COLUMNS, BOARD_ROWS, BoardKind, BoardWidget, Cells, WIDGET_ACCENT, WidgetContent, WidgetData, WidgetTile, fits, showing, stackFits, stackOf, stacksOf,
} from 'widgets';
import { draggedKind, dropCells } from './widget-drag';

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
 * always one the server accepts. Widgets are drawn with their real data, exactly as on a screen. Selection and exact
 * positions are also reachable by keyboard in the inspector.
 */
@Component({
  selector: 'ns-studio-canvas',
  imports: [TranslocoDirective, WidgetContent, WidgetTile],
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

  /** Data for the widgets that use a source, by widget id. */
  readonly data = input<Readonly<Record<string, WidgetData>>>({});

  /** The language to draw dates and numbers in. */
  readonly locale = input<string | null>('nb');

  /** Emitted when a widget is clicked. */
  readonly select = output<string | null>();

  /** Emitted when a drag ends on a new valid place. */
  readonly moved = output<{ id: string; cells: Cells }>();

  /** Where the widget being dragged is shown right now. */
  protected readonly preview = signal<{ id: string; cells: Cells } | null>(null);

  /** Emitted when a widget from the palette is dropped where it fits. */
  readonly dropped = output<{ kind: BoardKind; cells: Cells }>();

  /** Where a widget dragged from the palette would land, and whether it fits there. */
  protected readonly ghost = signal<{ kind: BoardKind; cells: Cells; fits: boolean } | null>(null);

  /** Each kind's colour, for the ghost. */
  protected readonly accent = WIDGET_ACCENT;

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
  /** The places on the board: widgets alone, or stacked on the same cells. */
  protected readonly stacks = computed(() => stacksOf(this.widgets()));

  /**
   * The card a stack shows in Studio: the selected one, so it can be worked on, otherwise the one a screen would show.
   * @param stack The stack.
   * @returns The card.
   */
  protected cardOf(stack: readonly BoardWidget[]): BoardWidget {
    return stack.find((w) => w.id === this.selected()) ?? showing(stack, this.data(), new Date(), this.timeZone())[0];
  }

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
    // A stack moves and resizes as one: every card must fit, clear of the board's other widgets.
    const stack = stackOf(this.widgets(), drag.id);
    const others = this.widgets().filter((w) => !stack.includes(w));
    if (stackFits(stack, cells, others)) this.preview.set({ id: drag.id, cells });
  }

  /** Ends the drag and reports the new place, if it changed. */
  protected end(): void {
    const p = this.preview();
    if (this.drag && p) this.moved.emit(p);
    this.drag = null;
    this.preview.set(null);
  }

  /**
   * Follows a widget dragged from the palette and shows where it would land.
   * @param event The drag over the canvas.
   */
  protected dragOver(event: DragEvent): void {
    const kind = draggedKind(event);
    if (!kind) return;
    event.preventDefault();
    const cells = this.cellsAt(event, kind);
    const ok = fits(kind, cells, this.widgets());
    if (event.dataTransfer) event.dataTransfer.dropEffect = ok ? 'copy' : 'none';
    this.ghost.set({ kind, cells, fits: ok });
  }

  /**
   * Places a widget dragged from the palette, if it fits where it was dropped.
   * @param event The drop.
   */
  protected drop(event: DragEvent): void {
    const kind = draggedKind(event);
    this.ghost.set(null);
    if (!kind) return;
    event.preventDefault();
    const cells = this.cellsAt(event, kind);
    if (fits(kind, cells, this.widgets())) this.dropped.emit({ kind, cells });
  }

  /**
   * Hides the ghost when the drag leaves the canvas (not when it only moves over a widget inside it).
   * @param event The drag leaving an element.
   */
  protected dragLeave(event: DragEvent): void {
    const to = event.relatedTarget as Node | null;
    if (!to || !this.surface().nativeElement.contains(to)) this.ghost.set(null);
  }

  private cellsAt(event: DragEvent, kind: BoardKind): Cells {
    const rect = this.surface().nativeElement.getBoundingClientRect();
    return dropCells(kind, ((event.clientX - rect.left) / rect.width) * BOARD_COLUMNS, ((event.clientY - rect.top) / rect.height) * BOARD_ROWS);
  }
}
