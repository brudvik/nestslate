import { BOARD_COLUMNS, BOARD_KINDS, BOARD_ROWS, BoardKind, Cells, START_SIZE } from 'widgets';

/**
 * Dragging a new widget from Studio's palette onto the canvas. The kind travels in the drag's data type, because a
 * browser only lets the drop target read the data itself on drop, while the canvas needs the kind on every move to
 * show where the widget would land.
 */
const TYPE_PREFIX = 'application/x-nestslate-widget-';

/**
 * Starts dragging a kind.
 * @param event The palette tile's drag start.
 * @param kind The widget kind.
 */
export function startWidgetDrag(event: DragEvent, kind: BoardKind): void {
  if (!event.dataTransfer) return;
  event.dataTransfer.setData(TYPE_PREFIX + kind, kind);
  event.dataTransfer.effectAllowed = 'copy';
}

/**
 * The kind being dragged, if the drag came from the palette.
 * @param event A drag event over the canvas.
 * @returns The kind, or `null` for anything else (files, text).
 */
export function draggedKind(event: DragEvent): BoardKind | null {
  const type = [...(event.dataTransfer?.types ?? [])].find((t) => t.startsWith(TYPE_PREFIX));
  const kind = type?.slice(TYPE_PREFIX.length);
  return (BOARD_KINDS as readonly string[]).includes(kind ?? '') ? (kind as BoardKind) : null;
}

/**
 * Where a new widget lands: at its start size, centred on the pointer and kept inside the board.
 * @param kind The widget kind.
 * @param column The column under the pointer, with fractions.
 * @param row The row under the pointer, with fractions.
 * @returns The cells it would cover.
 */
export function dropCells(kind: BoardKind, column: number, row: number): Cells {
  const { w, h } = START_SIZE[kind];
  const clamp = (value: number, max: number) => Math.min(Math.max(value, 0), max);
  return {
    x: clamp(Math.round(column - w / 2), BOARD_COLUMNS - w),
    y: clamp(Math.round(row - h / 2), BOARD_ROWS - h),
    width: w,
    height: h,
  };
}
