import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { CALENDAR_COLORS } from 'widgets';
import { FamilySource } from '../../core/sources/sources-api';

/** The most calendars one widget combines; matches the server and the number of calendar colours. */
export const MAX_CALENDARS = CALENDAR_COLORS.length;

/**
 * Chooses which of the family's calendars a calendar widget combines. Each widget has its own choice, so one screen
 * can show three calendars together and another screen two others. The order of ticking is the order of the colours
 * on the screen; the dot beside a chosen calendar shows its colour.
 */
@Component({
  selector: 'ns-calendar-picker',
  imports: [TranslocoDirective],
  template: `
    <fieldset class="picker" *transloco="let t">
      <legend>{{ t('studio.calendars') }}</legend>
      @for (c of calendars(); track c.id) {
        @let at = chosen().indexOf(c.id);
        <label class="row">
          <input type="checkbox" [checked]="at >= 0" [disabled]="at < 0 && full()" (change)="toggle(c.id)" />
          <span class="dot" [class.off]="at < 0" [style.background]="at >= 0 ? colors[at] : null" aria-hidden="true"></span>
          <span class="name">{{ c.name }}</span>
        </label>
      }
      <small class="hint">{{ t(full() ? 'studio.calendarsFull' : 'studio.calendarsHint', { max: max }) }}</small>
    </fieldset>
  `,
  styles: `
    .picker { display: flex; flex-direction: column; gap: 4px; width: 100%; margin: 0; padding: 0; border: 0; }
    legend { margin-bottom: 6px; font-size: 14px; font-weight: 600; }
    .row { display: flex; align-items: center; gap: 10px; min-height: 36px; margin: 0; font-size: 15px; font-weight: 500; cursor: pointer; }
    .row input { width: auto; min-height: 0; }
    .dot { flex: none; width: 12px; height: 12px; border-radius: 50%; }
    .dot.off { box-shadow: inset 0 0 0 1px var(--ns-line); }
    .name { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .hint { font-size: 13px; color: var(--ns-muted); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CalendarPicker {
  /** The family's calendars. */
  readonly calendars = input<readonly FamilySource[]>([]);

  /** The ids chosen now, in order. */
  readonly chosen = input<readonly string[]>([]);

  /** Emitted with the new choice, in order. */
  readonly changed = output<string[]>();

  /** Each position's colour. */
  protected readonly colors = CALENDAR_COLORS;

  /** The most that can be chosen. */
  protected readonly max = MAX_CALENDARS;

  /** Whether no more can be chosen. */
  protected readonly full = computed(() => this.chosen().length >= MAX_CALENDARS);

  /**
   * Adds a calendar at the end, or removes it (the ones after it move up a colour).
   * @param id The calendar.
   */
  protected toggle(id: string): void {
    const chosen = this.chosen();
    this.changed.emit(chosen.includes(id) ? chosen.filter((c) => c !== id) : [...chosen, id].slice(0, MAX_CALENDARS));
  }
}
