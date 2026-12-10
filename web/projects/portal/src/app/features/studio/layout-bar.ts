import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { BoardLayoutView } from 'widgets';
import { LayoutTimes } from './studio-layouts';

/** Every half hour of the day, for the time pickers. */
const HALF_HOURS = Array.from({ length: 48 }, (_, i) => i * 30);

/**
 * Studio's switch between a board's layouts: its own, and others for parts of the day («Kveld» from 17:00 to 22:00).
 * The layout being edited shows its name and window; a new layout starts as a copy of the one on the canvas.
 */
@Component({
  selector: 'ns-layout-bar',
  imports: [FormsModule, TranslocoDirective],
  template: `
    <nav class="bar" *transloco="let t" [attr.aria-label]="t('studio.layouts.title')">
      <button type="button" class="tab" [class.on]="current() === null" [attr.aria-pressed]="current() === null" (click)="switchTo.emit(null)">
        {{ t('studio.layouts.own') }}
      </button>
      @for (l of layouts(); track l.id) {
        <button type="button" class="tab" [class.on]="current() === l.id" [attr.aria-pressed]="current() === l.id" (click)="switchTo.emit(l.id)">
          {{ l.name }} <small>{{ time(l.startMinute) }}–{{ time(l.endMinute) }}</small>
        </button>
      }
      @if (canAdd()) {
        <button type="button" class="tab add" (click)="added.emit({ name: t('studio.layouts.evening'), startMinute: 17 * 60, endMinute: 22 * 60 })">
          + {{ t('studio.layouts.add') }}
        </button>
      }
      @if (layout(); as l) {
        <span class="edit">
          <input [attr.aria-label]="t('studio.layouts.name')" maxlength="40" [ngModel]="l.name" (ngModelChange)="edited.emit({ name: $event, startMinute: l.startMinute, endMinute: l.endMinute })" />
          <select [attr.aria-label]="t('studio.layouts.from')" [ngModel]="l.startMinute" (ngModelChange)="edited.emit({ name: l.name, startMinute: +$event, endMinute: l.endMinute })">
            @for (m of halfHours; track m) { <option [ngValue]="m">{{ time(m) }}</option> }
          </select>
          <span class="dash" aria-hidden="true">–</span>
          <select [attr.aria-label]="t('studio.layouts.to')" [ngModel]="l.endMinute" (ngModelChange)="edited.emit({ name: l.name, startMinute: l.startMinute, endMinute: +$event })">
            @for (m of halfHours; track m) { <option [ngValue]="m">{{ time(m) }}</option> }
          </select>
          <button type="button" class="ns-button ghost" (click)="removed.emit()">{{ t('studio.layouts.remove') }}</button>
        </span>
      } @else if (layouts().length) {
        <span class="hint">{{ t('studio.layouts.ownHint') }}</span>
      }
    </nav>
  `,
  styles: `
    .bar { display: flex; flex-wrap: wrap; align-items: center; gap: 6px; padding: 8px 12px; border-bottom: 1px solid var(--ns-line); }
    .tab { min-height: 32px; padding: 4px 12px; border: 1px solid var(--ns-line); border-radius: 999px; background: var(--ns-bg);
      color: var(--ns-ink); font: inherit; font-size: 14px; cursor: pointer; }
    .tab.on { border-color: var(--ns-primary); box-shadow: inset 0 0 0 1px var(--ns-primary); font-weight: 700; }
    .tab small { color: var(--ns-muted); font-weight: 400; }
    .tab.add { border-style: dashed; color: var(--ns-muted); }
    /* Fields and button stretch to one height, so the row lines up. */
    .edit { display: flex; align-items: stretch; gap: 6px; margin-left: auto; }
    .edit > * { margin: 0; box-sizing: border-box; }
    .edit .ns-button { min-height: 0; padding-block: 0; }
    .dash { display: flex; align-items: center; }
    .edit input { width: 120px; }
    .edit select { width: auto; }
    .hint { margin-left: auto; font-size: 13px; color: var(--ns-muted); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LayoutBar {
  /** The board's other layouts. */
  readonly layouts = input.required<readonly BoardLayoutView[]>();

  /** The layout being edited, or `null` for the board's own. */
  readonly current = input<string | null>(null);

  /** Whether another layout can be added. */
  readonly canAdd = input(true);

  /** Emitted to edit another layout (`null`: the board's own). */
  readonly switchTo = output<string | null>();

  /** Emitted to add a layout. */
  readonly added = output<LayoutTimes>();

  /** Emitted with a new name or window for the layout being edited. */
  readonly edited = output<LayoutTimes>();

  /** Emitted to remove the layout being edited. */
  readonly removed = output<void>();

  /** The half hours offered. */
  protected readonly halfHours = HALF_HOURS;

  /** The layout being edited. */
  protected readonly layout = computed(() => this.layouts().find((l) => l.id === this.current()) ?? null);

  /**
   * Minutes after midnight as `HH:mm`.
   * @param minute Minutes after midnight.
   * @returns The time.
   */
  protected time(minute: number): string {
    return `${String(Math.floor(minute / 60)).padStart(2, '0')}:${String(minute % 60).padStart(2, '0')}`;
  }
}
