import { computed, signal } from '@angular/core';
import { BoardLayoutView, BoardWidget, MAX_LAYOUTS } from 'widgets';

/** Settings for a layout: its name and when it applies. */
export interface LayoutTimes {
  /** Its name. */
  name: string;
  /** When it starts, minutes after midnight. */
  startMinute: number;
  /** When it ends. */
  endMinute: number;
}

/**
 * Keeps a board's layouts while Studio edits one of them. The canvas always edits one list of widgets: the board's own
 * (`current` is `null`) or one of the other layouts. Switching keeps what was edited, so nothing is lost before saving.
 */
export class StudioLayouts {
  /** The board's other layouts; the one being edited may hold widgets older than the canvas until {@link all}. */
  readonly layouts = signal<BoardLayoutView[]>([]);

  /** The layout being edited, or `null` for the board's own. */
  readonly current = signal<string | null>(null);

  /** The layout being edited, or `null` for the board's own. */
  readonly currentLayout = computed(() => this.layouts().find((l) => l.id === this.current()) ?? null);

  /** Whether another layout can be added. */
  readonly canAdd = computed(() => this.layouts().length < MAX_LAYOUTS);

  private own: BoardWidget[] = [];

  /**
   * Starts from a loaded board, editing its own layout.
   * @param layouts Its other layouts.
   */
  load(layouts: BoardLayoutView[] | undefined): void {
    this.layouts.set(layouts ?? []);
    this.current.set(null);
  }

  /**
   * Switches to another layout.
   * @param id The layout, or `null` for the board's own.
   * @param editing The widgets on the canvas now.
   * @returns The widgets to put on the canvas.
   */
  switchTo(id: string | null, editing: BoardWidget[]): BoardWidget[] {
    this.keep(editing);
    this.current.set(id);
    return id === null ? this.own : (this.layouts().find((l) => l.id === id)?.widgets ?? []);
  }

  /**
   * Adds a layout that starts as a copy of the one on the canvas (with new widget ids), and switches to it.
   * @param times Its name and window.
   * @param editing The widgets on the canvas now.
   * @returns The widgets to put on the canvas.
   */
  add(times: LayoutTimes, editing: BoardWidget[]): BoardWidget[] {
    this.keep(editing);
    const widgets = editing.map((w) => ({ ...w, id: crypto.randomUUID(), settings: { ...w.settings } }));
    const layout: BoardLayoutView = { id: crypto.randomUUID(), ...times, widgets };
    this.layouts.update((all) => [...all, layout]);
    this.current.set(layout.id);
    return widgets;
  }

  /**
   * Changes the name or window of the layout being edited.
   * @param times The new name and window.
   */
  edit(times: LayoutTimes): void {
    this.layouts.update((all) => all.map((l) => (l.id === this.current() ? { ...l, ...times } : l)));
  }

  /**
   * Removes the layout being edited and goes back to the board's own.
   * @returns The widgets to put on the canvas.
   */
  remove(): BoardWidget[] {
    this.layouts.update((all) => all.filter((l) => l.id !== this.current()));
    this.current.set(null);
    return this.own;
  }

  /**
   * Everything to save.
   * @param editing The widgets on the canvas now.
   * @returns The board's own widgets and its other layouts.
   */
  all(editing: BoardWidget[]): { widgets: BoardWidget[]; layouts: BoardLayoutView[] } {
    this.keep(editing);
    return { widgets: this.own, layouts: this.layouts() };
  }

  private keep(editing: BoardWidget[]): void {
    const id = this.current();
    if (id === null) this.own = editing;
    else this.layouts.update((all) => all.map((l) => (l.id === id ? { ...l, widgets: editing } : l)));
  }
}
