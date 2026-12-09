import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { BOARD_KINDS, BoardKind, BoardWidget, Cells, WIDGET_ACCENT, firstFreeSpot } from 'widgets';
import { DashboardsApi } from '../../core/dashboards/dashboards-api';
import { errorKey } from '../../core/http/api-error';
import { TopBar } from '../../shared/top-bar';
import { StudioCanvas } from './studio-canvas';
import { WidgetInspector } from './widget-inspector';

/**
 * NestSlate Studio (`/families/:familyId/dashboards/:dashboardId`): add widgets from the palette, drag and resize them
 * on the canvas, adjust them in the inspector, and save the whole board. Displays showing it redraw at once.
 * Members see the board read-only.
 */
@Component({
  selector: 'ns-studio-page',
  imports: [FormsModule, RouterLink, TranslocoDirective, TopBar, StudioCanvas, WidgetInspector],
  templateUrl: './studio.page.html',
  styleUrl: './studio.page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudioPage implements OnInit {
  private readonly api = inject(DashboardsApi);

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

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** The selected widget. */
  protected readonly selected = computed(() => this.widgets().find((w) => w.id === this.selectedId()) ?? null);

  /** The widgets other than the selected one. */
  protected readonly others = computed(() => this.widgets().filter((w) => w.id !== this.selectedId()));

  /** The kinds in the palette. */
  protected readonly kinds = BOARD_KINDS;

  /** Accent colours for the palette. */
  protected readonly accent = WIDGET_ACCENT;

  /** Loads the board. */
  ngOnInit(): Promise<void> {
    return this.run(async () => {
      const board = await this.api.get(this.familyId(), this.dashboardId());
      this.name.set(board.name);
      this.widgets.set(board.widgets);
      this.canEdit.set(board.canEdit);
    });
  }

  /**
   * Adds a widget at the first free place.
   * @param kind The widget kind.
   */
  protected add(kind: BoardKind): void {
    const cells = firstFreeSpot(kind, this.widgets());
    if (!cells) {
      this.error.set('studio.full');
      return;
    }
    const widget: BoardWidget = { id: crypto.randomUUID(), kind, ...cells, settings: {} };
    this.change([...this.widgets(), widget]);
    this.selectedId.set(widget.id);
  }

  /**
   * Moves or resizes a widget after a drag.
   * @param move The widget and its new cells.
   */
  protected moved(move: { id: string; cells: Cells }): void {
    this.change(this.widgets().map((w) => (w.id === move.id ? { ...w, ...move.cells } : w)));
  }

  /**
   * Replaces a widget changed in the inspector.
   * @param widget The changed widget.
   */
  protected update(widget: BoardWidget): void {
    this.change(this.widgets().map((w) => (w.id === widget.id ? widget : w)));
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
  protected rename(name: string): void {
    this.name.set(name);
    this.dirty.set(true);
    this.saved.set(false);
  }

  /** Saves name and layout. */
  protected save(): Promise<void> {
    return this.run(async () => {
      await this.api.save(this.familyId(), this.dashboardId(), this.name().trim(), this.widgets());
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
