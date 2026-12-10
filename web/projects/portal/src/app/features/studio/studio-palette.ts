import { ChangeDetectionStrategy, Component, output } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { BOARD_KINDS, BoardKind, MIN_SIZE, WIDGET_ACCENT } from 'widgets';
import { startWidgetDrag } from './widget-drag';

/**
 * Studio's widget palette: every kind as a tile in its own colour with its smallest size. Drag a tile onto the
 * canvas to place it there, or click it (or press Enter) to put it in the first free place.
 */
@Component({
  selector: 'ns-studio-palette',
  imports: [TranslocoDirective],
  template: `
    <section class="palette" *transloco="let t" [attr.aria-label]="t('studio.add')">
      <h2>{{ t('studio.add') }}</h2>
      <ul>
        @for (kind of kinds; track kind) {
          <li>
            <button type="button" class="tile" draggable="true" [style.--accent]="accent[kind]"
              (dragstart)="drag($event, kind)" (click)="add.emit(kind)">
              <span class="swatch" aria-hidden="true"></span>
              <span class="text">
                <strong>{{ t('widgets.' + kind) }}</strong>
                <small>{{ t('studio.minSize', { w: size[kind].w, h: size[kind].h }) }}</small>
              </span>
            </button>
          </li>
        }
      </ul>
      <p class="hint">{{ t('studio.paletteHint') }}</p>
    </section>
  `,
  styles: `
    :host { display: flex; flex-direction: column; min-height: 0; }
    .palette { display: flex; flex-direction: column; gap: 10px; min-height: 0; padding: 16px 12px; overflow-y: auto; }
    h2 { padding: 0 6px; font-size: 12px; font-weight: 700; letter-spacing: 0.06em; text-transform: uppercase; color: var(--ns-muted); }
    ul { list-style: none; margin: 0; padding: 0; display: flex; flex-direction: column; gap: 6px; }
    .tile { display: flex; align-items: center; gap: 10px; width: 100%; min-height: 52px; padding: 8px 10px;
      border: 1px solid var(--ns-line); border-radius: var(--ns-radius-small); background: var(--ns-bg); color: var(--ns-ink);
      font: inherit; text-align: left; cursor: grab; }
    .tile:hover { border-color: var(--accent); }
    .tile:active { cursor: grabbing; }
    .swatch { flex: none; width: 28px; height: 20px; border-radius: 5px; background: color-mix(in srgb, var(--accent) 75%, var(--ns-ink));
      box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--ns-ink) 25%, transparent); }
    .text { display: flex; flex-direction: column; line-height: 1.25; }
    strong { font-size: 14px; }
    small { font-size: 12px; color: var(--ns-muted); }
    .hint { margin: 4px 6px 0; font-size: 13px; color: var(--ns-muted); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudioPalette {
  /** Emitted when a tile is clicked: add that kind in the first free place. */
  readonly add = output<BoardKind>();

  /** The kinds Studio offers. */
  protected readonly kinds = BOARD_KINDS;

  /** Each kind's colour. */
  protected readonly accent = WIDGET_ACCENT;

  /** Each kind's smallest size. */
  protected readonly size = MIN_SIZE;

  /**
   * Starts dragging a tile.
   * @param event The drag start.
   * @param kind Its kind.
   */
  protected drag(event: DragEvent, kind: BoardKind): void {
    startWidgetDrag(event, kind);
  }
}
