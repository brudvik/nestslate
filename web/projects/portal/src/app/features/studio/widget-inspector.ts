import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import {
  BOARD_COLUMNS, BOARD_ROWS, BoardKind, BoardWidget, Cells, DEFAULT_OCCASION_DAYS, DEFAULT_WASTE_DAYS, MIN_SIZE, POWER_PLANS, daysSetting,
  stackFits, PHOTO_SECONDS,
} from 'widgets';
import { FamilySource } from '../../core/sources/sources-api';
import { FamilyListView } from '../../core/family/lists-api';
import { CalendarPicker } from './calendar-picker';
import { SmartHomePicker } from './smart-home-picker';
import { StackEditor } from './stack-editor';
import { TimerSettings } from './timer-settings';
import { ChosenStop, TransitStop } from './transit-stop';
import { ChosenPlace, WeatherPlace } from './weather-place';

/**
 * Settings for the selected widget: exact position and size (the keyboard way to do what dragging does), the widget's
 * own options (the clock's, the weather widget's place, the calendars combined, the waste source, the power price area, the
 * transit stop), and removing it. A position that would overlap or leave the grid is refused with a message.
 */
@Component({
  selector: 'ns-widget-inspector',
  imports: [FormsModule, TranslocoDirective, WeatherPlace, TransitStop, CalendarPicker, StackEditor, SmartHomePicker, TimerSettings],
  templateUrl: './widget-inspector.html',
  styleUrl: './widget-inspector.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WidgetInspector {
  /** The selected widget. */
  readonly widget = input.required<BoardWidget>();

  /** The other widgets, to check for overlap. */
  readonly others = input.required<readonly BoardWidget[]>();

  /** How a family can pay for power. */
  protected readonly plans = POWER_PLANS;

  /** The times offered per photo. */
  protected readonly photoSeconds = PHOTO_SECONDS;

  /** The stack the widget is in, highest priority first (just the widget when it stands alone). */
  readonly stack = input<readonly BoardWidget[]>([]);

  /** Emitted to select another card of the stack. */
  readonly pick = output<string>();

  /** Emitted with the stack's card ids in a new order. */
  readonly reorder = output<string[]>();

  /** Emitted with a kind of card to put on the stack. */
  readonly stackOn = output<BoardKind>();

  /** Day limits offered for occasions in a stack. */
  protected readonly occasionDays = [0, 1, 3, 7, 14, 30];

  /** Day limits offered for waste collection in a stack. */
  protected readonly wasteDays = [0, 1, 2, 3, 7];

  /** The day limit set on the widget, or its kind's default. */
  protected readonly withinDays = computed(() =>
    daysSetting(this.widget(), 'withinDays', this.widget().kind === 'waste' ? DEFAULT_WASTE_DAYS : DEFAULT_OCCASION_DAYS));

  /** The family, for choices asked live (smart home). */
  readonly familyId = input('');

  /** What a smart-home widget shows, in order. */
  protected readonly smartEntities = computed(() => {
    const value = this.widget().settings['entities'];
    return Array.isArray(value) ? value.filter((v): v is string => typeof v === 'string') : [];
  });

  /** The family's sources, to choose from. */
  readonly sources = input<readonly FamilySource[]>([]);

  /** The family's lists, for shopping and task widgets. */
  readonly lists = input<readonly FamilyListView[]>([]);

  /** The lists a shopping or task widget can show: those of its kind. */
  protected readonly listChoices = computed(() => {
    const kind = this.widget().kind === 'shopping' ? 'Shopping' : 'Tasks';
    return this.lists().filter((l) => l.kind === kind);
  });

  /** Whether weather is turned on for this installation. */
  readonly weatherEnabled = input(true);

  /** Whether transit is turned on for this installation. */
  readonly transitEnabled = input(true);

  /** The power price areas. */
  protected readonly areas = ['NO1', 'NO2', 'NO3', 'NO4', 'NO5'] as const;

  /** Emitted with the changed widget. */
  readonly changed = output<BoardWidget>();

  /** Emitted to remove the widget. */
  readonly removed = output<string>();

  /** Whether the last position typed was refused. */
  protected readonly refused = signal(false);

  /** Grid size, for the inputs' limits. */
  protected readonly columns = BOARD_COLUMNS;

  /** Grid size, for the inputs' limits. */
  protected readonly rows = BOARD_ROWS;

  /** The sources that fit the selected widget: calendars for the calendar, waste calendars for waste, feeds for news. */
  protected readonly choices = computed(() => {
    const kind = this.widget().kind === 'waste' ? 'Waste' : this.widget().kind === 'news' ? 'Feed' : 'Calendar';
    return this.sources().filter((s) => s.kind === kind);
  });

  /** The calendars a calendar widget combines, in order (boards saved before combining have one `sourceId`). */
  protected readonly calendarIds = computed<string[]>(() => {
    const s = this.widget().settings;
    if (Array.isArray(s['sourceIds'])) return s['sourceIds'].filter((id): id is string => typeof id === 'string');
    return typeof s['sourceId'] === 'string' ? [s['sourceId']] : [];
  });

  /** The weather widget's place name, if chosen. */
  protected readonly placeName = computed(() => this.text('placeName'));

  /**
   * A text setting of the selected widget.
   * @param key The setting.
   * @returns Its value, or `null`.
   */
  protected text(key: string): string | null {
    const value = this.widget().settings[key];
    return typeof value === 'string' ? value : null;
  }

  /** @returns The minimum size of the selected widget's kind. */
  protected min() {
    // A stack is as small as its largest card allows.
    const kinds = (this.stack().length ? this.stack() : [this.widget()]).map((w) => MIN_SIZE[w.kind]);
    return { w: Math.max(...kinds.map((k) => k.w)), h: Math.max(...kinds.map((k) => k.h)) };
  }


  /**
   * Applies one typed position or size value. Columns and rows are shown from 1, stored from 0.
   * @param field Which value.
   * @param value What was typed.
   */
  protected place(field: keyof Cells, value: number | string): void {
    const n = Number(value);
    if (!Number.isInteger(n)) return;
    const w = this.widget();
    const cells: Cells = { x: w.x, y: w.y, width: w.width, height: w.height, [field]: field === 'x' || field === 'y' ? n - 1 : n };
    const ok = stackFits(this.stack().length ? this.stack() : [w], cells, this.others());
    this.refused.set(!ok);
    if (ok) this.changed.emit({ ...w, ...cells });
  }

  /**
   * Changes one of the widget's own settings.
   * @param key The setting.
   * @param value Its new value.
   */
  protected setting(key: string, value: unknown): void {
    const w = this.widget();
    this.changed.emit({ ...w, settings: { ...w.settings, [key]: value } });
  }

  /**
   * Changes several settings at once (a chosen place sets name and position together, a stop its id and name).
   * @param values The new values.
   */
  protected settings(values: ChosenPlace | ChosenStop): void {
    const w = this.widget();
    this.changed.emit({ ...w, settings: { ...w.settings, ...values } });
  }

  /**
   * Sets the calendars a calendar widget combines, replacing a single `sourceId` from before.
   * @param ids The calendars, in order.
   */
  protected chooseCalendars(ids: string[]): void {
    const w = this.widget();
    const rest = Object.fromEntries(Object.entries(w.settings).filter(([key]) => key !== 'sourceId'));
    this.changed.emit({ ...w, settings: { ...rest, sourceIds: ids } });
  }
}
