import { WidgetKind } from './widget-kind';

/** Columns in a board, as in the API (`WidgetCatalog.Columns`). */
export const BOARD_COLUMNS = 12;

/** Rows in a board, fixed so a board fills a screen exactly (`WidgetCatalog.Rows`). */
export const BOARD_ROWS = 8;

/** The kinds a board can hold today, in the order Studio offers them. */
export const BOARD_KINDS = ['clock', 'weather', 'calendar', 'waste', 'power', 'transit', 'messages', 'occasions', 'shopping', 'tasks', 'photos', 'smartHome', 'news', 'timer', 'menu'] as const satisfies readonly WidgetKind[];

/** One of {@link BOARD_KINDS}. */
export type BoardKind = (typeof BOARD_KINDS)[number];

/** Smallest size per kind in cells, the same rules the API enforces. */
export const MIN_SIZE: Readonly<Record<BoardKind, { w: number; h: number }>> = {
  clock: { w: 2, h: 1 },
  weather: { w: 2, h: 1 },
  calendar: { w: 3, h: 2 },
  waste: { w: 2, h: 1 },
  power: { w: 2, h: 1 },
  transit: { w: 3, h: 2 },
  messages: { w: 2, h: 1 },
  occasions: { w: 2, h: 1 },
  shopping: { w: 2, h: 1 },
  tasks: { w: 2, h: 1 },
  photos: { w: 2, h: 2 },
  smartHome: { w: 2, h: 1 },
  news: { w: 2, h: 1 },
  timer: { w: 2, h: 2 },
  menu: { w: 2, h: 2 },
};

/**
 * The size a new widget starts at in Studio: room for its full view. It can then be made smaller, down to
 * {@link MIN_SIZE}, where it shows a compact view.
 */
export const START_SIZE: Readonly<Record<BoardKind, { w: number; h: number }>> = {
  clock: { w: 2, h: 2 },
  weather: { w: 3, h: 2 },
  calendar: { w: 4, h: 3 },
  waste: { w: 2, h: 2 },
  power: { w: 3, h: 2 },
  transit: { w: 4, h: 3 },
  messages: { w: 3, h: 2 },
  occasions: { w: 3, h: 2 },
  shopping: { w: 3, h: 3 },
  tasks: { w: 4, h: 2 },
  photos: { w: 4, h: 3 },
  smartHome: { w: 4, h: 2 },
  news: { w: 4, h: 2 },
  timer: { w: 3, h: 2 },
  menu: { w: 3, h: 3 },
};

/** A widget placed on a board, as the API sends and receives it. */
export interface BoardWidget {
  /** Stable id. */
  id: string;
  /** Widget kind. */
  kind: BoardKind;
  /** First column, from 0. */
  x: number;
  /** First row, from 0. */
  y: number;
  /** Columns covered. */
  width: number;
  /** Rows covered. */
  height: number;
  /** Settings object; never secrets. */
  settings: Record<string, unknown>;
}

/** A rectangle in grid cells. */
export type Cells = Pick<BoardWidget, 'x' | 'y' | 'width' | 'height'>;

/**
 * Whether two rectangles share a cell.
 * @param a One rectangle.
 * @param b The other.
 * @returns `true` when they overlap.
 */
export function overlaps(a: Cells, b: Cells): boolean {
  return a.x < b.x + b.width && b.x < a.x + a.width && a.y < b.y + b.height && b.y < a.y + a.height;
}

/**
 * Whether a widget can sit at a place: inside the grid, big enough, and not on top of another widget.
 * @param kind The widget kind.
 * @param cells Where it would sit.
 * @param others The other widgets (the widget itself excluded).
 * @returns `true` when the place is free and valid.
 */
export function fits(kind: BoardKind, cells: Cells, others: readonly Cells[]): boolean {
  const min = MIN_SIZE[kind];
  return cells.x >= 0 && cells.y >= 0 && cells.width >= min.w && cells.height >= min.h
    && cells.x + cells.width <= BOARD_COLUMNS && cells.y + cells.height <= BOARD_ROWS
    && others.every((o) => !overlaps(cells, o));
}

/**
 * The first free place for a new widget, scanning row by row from the top left: at its start size, or at its minimum
 * size when the board has no room for that.
 * @param kind The widget kind.
 * @param others The widgets already on the board.
 * @returns Where it fits, or `null` when the board is full.
 */
export function firstFreeSpot(kind: BoardKind, others: readonly Cells[]): Cells | null {
  for (const { w, h } of [START_SIZE[kind], MIN_SIZE[kind]]) {
    for (let y = 0; y + h <= BOARD_ROWS; y++) {
      for (let x = 0; x + w <= BOARD_COLUMNS; x++) {
        const cells = { x, y, width: w, height: h };
        if (fits(kind, cells, others)) return cells;
      }
    }
  }
  return null;
}
