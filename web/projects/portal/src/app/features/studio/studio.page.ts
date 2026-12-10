import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { BoardKind, BoardWidget, Cells, firstFreeSpot, sameCells, stackOf } from 'widgets';
import { DashboardsApi } from '../../core/dashboards/dashboards-api';
import { LayoutBar } from './layout-bar';
import { FamilySource, SourcesApi } from '../../core/sources/sources-api';
import { FamilyListView, ListsApi } from '../../core/family/lists-api';
import { errorKey } from '../../core/http/api-error';
import { Icon } from '../../shared/icon';
import { StudioCanvas } from './studio-canvas';
import { StudioPalette } from './studio-palette';
import { LayoutTimes, StudioLayouts } from './studio-layouts';
import { studioPreview } from './studio-preview';
import { WidgetInspector } from './widget-inspector';

/**
 * NestSlate Studio (`/families/:familyId/dashboards/:dashboardId`): add widgets from the palette, drag and resize them
 * on the canvas, adjust them in the inspector, and save the whole board. Displays showing it redraw at once.
 * Members see the board read-only.
 */
@Component({
  selector: 'ns-studio-page',
  imports: [FormsModule, RouterLink, TranslocoDirective, Icon, LayoutBar, StudioCanvas, StudioPalette, WidgetInspector],
  templateUrl: './studio.page.html',
  styleUrl: './studio.page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudioPage implements OnInit {
  private readonly api = inject(DashboardsApi);
  private readonly sourcesApi = inject(SourcesApi);
  private readonly listsApi = inject(ListsApi);

  /** The family, from the route. */
  readonly familyId = input.required<string>();

  /** The board, from the route. */
  readonly dashboardId = input.required<string>();

  /** The board's name being edited. */
  protected readonly name = signal('');

  /** The layout being edited. */
  protected readonly widgets = signal<BoardWidget[]>([]);

  /** The selected widget's id. */
  protected readonly selectedId = signal<string | null>(null);

  /** Whether I may change the board; `null` while loading. */
  protected readonly canEdit = signal<boolean | null>(null);

  /** Whether there are unsaved changes. */
  protected readonly dirty = signal(false);

  /** Whether the last save went through. */
  protected readonly saved = signal(false);

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** The family's sources, for calendar and waste widgets. */
  protected readonly sources = signal<FamilySource[]>([]);

  /** The family's lists, for shopping and task widgets. */
  protected readonly lists = signal<FamilyListView[]>([]);

  /** Whether weather is turned on for this installation. */
  protected readonly weatherEnabled = signal(true);

  /** Whether transit is turned on for this installation. */
  protected readonly transitEnabled = signal(true);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** The selected widget. */
  protected readonly selected = computed(() => this.widgets().find((w) => w.id === this.selectedId()) ?? null);

  /** The data each widget would show on a screen, so the canvas looks like the result. */
  protected readonly previewData = studioPreview(this.familyId, this.widgets);

  /** The board's layouts: its own and others for parts of the day. */
  protected readonly layouts = new StudioLayouts();

  /** The portal's language, for dates and numbers on the canvas. */
  protected readonly lang = toSignal(inject(TranslocoService).langChanges$, { initialValue: 'nb' });

  /** The widgets other than the selected one. */
  protected readonly others = computed(() => this.widgets().filter((w) => !this.stack().includes(w)));

  /** The stack the selected widget is in (just the widget when it stands alone). */
  protected readonly stack = computed(() => stackOf(this.widgets(), this.selectedId() ?? ''));



  /** Loads the board. */
  ngOnInit(): Promise<void> {
    return this.run(async () => {
      const board = await this.api.get(this.familyId(), this.dashboardId());
      this.name.set(board.name);
      this.widgets.set(board.widgets);
      this.layouts.load(board.layouts);
      this.canEdit.set(board.canEdit);
      // The inspector's choices; a failure here should not stop the board from loading.
      const [sources, status, lists] = await Promise.all([
        this.sourcesApi.list(this.familyId()).catch(() => []),
        this.sourcesApi.status().catch(() => ({ weatherEnabled: true, transitEnabled: true })),
        this.listsApi.list(this.familyId()).catch(() => []),
      ]);
      this.sources.set(sources);
      this.lists.set(lists);
      this.weatherEnabled.set(status.weatherEnabled);
      this.transitEnabled.set(status.transitEnabled);
    });
  }

  /**
   * Adds a widget in the first free place (a click in the palette).
   * @param kind The widget kind.
   */
  protected add(kind: BoardKind): void {
    const cells = firstFreeSpot(kind, this.widgets());
    if (!cells) {
      this.error.set('studio.full');
      return;
    }
    this.place({ kind, cells });
  }

  /**
   * Puts a new widget at a place (a drop from the palette, or the first free place).
   * @param drop The kind and where.
   */
  protected place(drop: { kind: BoardKind; cells: Cells }): void {
    const widget: BoardWidget = { id: crypto.randomUUID(), kind: drop.kind, ...drop.cells, settings: {} };
    this.change([...this.widgets(), widget]);
    this.selectedId.set(widget.id);
  }


  /**
   * Moves or resizes a widget after a drag.
   * @param move The widget and its new cells.
   */
  protected moved(move: { id: string; cells: Cells }): void {
    // A stack moves as one.
    const stack = stackOf(this.widgets(), move.id);
    this.change(this.widgets().map((w) => (stack.includes(w) ? { ...w, ...move.cells } : w)));
  }

  /**
   * Adds a card to the selected widget's stack, last (lowest priority), and selects it.
   * @param kind The new card's kind.
   */
  protected stackOn(kind: BoardKind): void {
    const stack = stackOf(this.widgets(), this.selectedId() ?? '');
    if (!stack.length) return;
    const last = stack[stack.length - 1];
    const card: BoardWidget = { id: crypto.randomUUID(), kind, x: last.x, y: last.y, width: last.width, height: last.height, settings: {} };
    const widgets = [...this.widgets()];
    widgets.splice(widgets.indexOf(last) + 1, 0, card);
    this.change(widgets);
    this.selectedId.set(card.id);
  }

  /**
   * Puts a stack's cards in a new priority order.
   * @param ids The stack's card ids, highest priority first.
   */
  protected reorder(ids: string[]): void {
    const byId = new Map(this.widgets().map((w) => [w.id, w]));
    const slots = this.widgets().map((w, i) => (ids.includes(w.id) ? i : -1)).filter((i) => i >= 0);
    const widgets = [...this.widgets()];
    slots.forEach((slot, n) => (widgets[slot] = byId.get(ids[n])!));
    this.change(widgets);
  }

  /**
   * Replaces a widget changed in the inspector.
   * @param widget The changed widget.
   */
  protected update(widget: BoardWidget): void {
    // Settings belong to the card; a new place or size applies to its whole stack.
    const before = this.widgets().find((w) => w.id === widget.id);
    const stack = before && !sameCells(before, widget) ? stackOf(this.widgets(), widget.id) : [];
    this.change(this.widgets().map((w) => (w.id === widget.id ? widget : stack.includes(w) ? { ...w, x: widget.x, y: widget.y, width: widget.width, height: widget.height } : w)));
  }


  /**
   * Removes a widget.
   * @param id The widget.
   */
  protected remove(id: string): void {
    this.selectedId.set(null);
    this.change(this.widgets().filter((w) => w.id !== id));
  }

  /** Renames the board (saved with the layout). */
  /**
   * Edits another of the board's layouts.
   * @param id The layout, or `null` for the board's own.
   */
  protected switchLayout(id: string | null): void {
    this.selectedId.set(null);
    this.widgets.set(this.layouts.switchTo(id, this.widgets()));
  }

  /**
   * Adds a layout for part of the day, starting as a copy of the one on the canvas.
   * @param times Its name and window.
   */
  protected addLayout(times: LayoutTimes): void {
    this.selectedId.set(null);
    this.change(this.layouts.add(times, this.widgets()));
  }

  /**
   * Renames the layout being edited or changes when it applies.
   * @param times The new name and window.
   */
  protected editLayout(times: LayoutTimes): void {
    this.layouts.edit(times);
    this.change(this.widgets());
  }

  /** Removes the layout being edited; the board's own comes back on the canvas. */
  protected removeLayout(): void {
    this.selectedId.set(null);
    this.change(this.layouts.remove());
  }

  protected rename(name: string): void {
    this.name.set(name);
    this.dirty.set(true);
    this.saved.set(false);
  }

  /** Saves name and layout. */
  protected save(): Promise<void> {
    return this.run(async () => {
      const all = this.layouts.all(this.widgets());
      await this.api.save(this.familyId(), this.dashboardId(), this.name().trim(), all.widgets, all.layouts);
      this.dirty.set(false);
      this.saved.set(true);
    });
  }

  private change(widgets: BoardWidget[]): void {
    this.widgets.set(widgets);
    this.dirty.set(true);
    this.saved.set(false);
    this.error.set(null);
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await action();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
