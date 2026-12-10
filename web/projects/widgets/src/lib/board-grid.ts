import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { BOARD_COLUMNS, BOARD_ROWS, BoardWidget } from './board-layout';
import { CalendarWidget } from './calendar-widget';
import { PowerWidget } from './power-widget';
import { TransitWidget } from './transit-widget';
import { ClockWidget } from './clock-widget';
import { WasteWidget } from './waste-widget';
import { WeatherWidget } from './weather-widget';
import { CalendarData, PowerData, TransitData, WasteData, WeatherData, WidgetData, statusKey } from './widget-data';
import { WidgetTile } from './widget-tile';

/**
 * Draws a board: a 12×8 grid that fills its container, each widget in its tile. Used by NestSlate Display (full
 * screen) and by Studio's preview. Widgets whose data comes from sources draw it from {@link BoardGrid.data}; until
 * there is data they show why (waiting, no source chosen, weather not set up, or the fetch error). Headings and
 * notes use the host app's translation keys `widgets.*`.
 */
@Component({
  selector: 'nsw-board-grid',
  imports: [TranslocoDirective, ClockWidget, WeatherWidget, CalendarWidget, WasteWidget, PowerWidget, TransitWidget, WidgetTile],
  template: `
    <div class="grid" [style.--cols]="columns" [style.--rows]="rows" *transloco="let t">
      @for (w of widgets(); track w.id) {
        <nsw-widget-tile [kind]="w.kind" [heading]="w.kind === 'clock' ? '' : t('widgets.' + w.kind)"
          [style.grid-column]="w.x + 1 + ' / span ' + w.width" [style.grid-row]="w.y + 1 + ' / span ' + w.height">
          @let d = data()[w.id];
          @if (w.kind === 'clock') {
            <nsw-clock-widget [settings]="w.settings" [timeZone]="timeZone()" [locale]="locale()" />
          } @else if (d?.data) {
            @switch (w.kind) {
              @case ('weather') {
                <nsw-weather-widget [data]="asWeather(d)" [placeName]="placeName(w)" [width]="w.width" [height]="w.height"
                  [timeZone]="timeZone()" [locale]="locale()" />
              }
              @case ('calendar') {
                <nsw-calendar-widget [data]="asCalendar(d)" [width]="w.width" [height]="w.height" [timeZone]="timeZone()" [locale]="locale()" />
              }
              @case ('waste') {
                <nsw-waste-widget [data]="asWaste(d)" [height]="w.height" [timeZone]="timeZone()" [locale]="locale()" />
              }
              @case ('power') {
                <nsw-power-widget [data]="asPower(d)" [includeVat]="w.settings['includeVat'] !== false" [width]="w.width" [height]="w.height"
                  [timeZone]="timeZone()" [locale]="locale()" />
              }
              @case ('transit') {
                <nsw-transit-widget [data]="asTransit(d)" [width]="w.width" [height]="w.height" [timeZone]="timeZone()" [locale]="locale()" />
              }
            }
          } @else {
            <p class="waiting">{{ t(statusKey(d?.status ?? 'waiting')) }}</p>
          }
        </nsw-widget-tile>
      }
    </div>
  `,
  styles: `
    :host { display: block; height: 100%; }
    .grid { height: 100%; display: grid; gap: 1.2vmin; grid-template-columns: repeat(var(--cols), minmax(0, 1fr));
      grid-template-rows: repeat(var(--rows), minmax(0, 1fr)); }
    nsw-widget-tile { min-height: 0; min-width: 0; }
    .waiting { margin: auto; text-align: center; font-size: 0.85em; color: color-mix(in srgb, var(--ns-dark-text) 50%, transparent); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardGrid {
  /** The widgets to draw. */
  readonly widgets = input.required<readonly BoardWidget[]>();

  /** Data for the widgets that use a source, by widget id. */
  readonly data = input<Readonly<Record<string, WidgetData>>>({});

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  /** Grid columns, for the template. */
  protected readonly columns = BOARD_COLUMNS;

  /** Grid rows, for the template. */
  protected readonly rows = BOARD_ROWS;

  /** The translation key of a status, for the template. */
  protected readonly statusKey = statusKey;

  /**
   * The place name a weather widget was given in Studio.
   * @param w The widget.
   * @returns The name, or nothing.
   */
  protected placeName(w: BoardWidget): string | null {
    return typeof w.settings['placeName'] === 'string' ? w.settings['placeName'] : null;
  }

  /**
   * Weather data, typed for the template.
   * @param d The widget's data.
   * @returns The forecast.
   */
  protected asWeather(d: WidgetData): WeatherData {
    return d.data as WeatherData;
  }

  /**
   * Calendar data, typed for the template.
   * @param d The widget's data.
   * @returns The events.
   */
  protected asCalendar(d: WidgetData): CalendarData {
    return d.data as CalendarData;
  }

  /**
   * Power data, typed for the template.
   * @param d The widget's data.
   * @returns The prices.
   */
  protected asPower(d: WidgetData): PowerData {
    return d.data as PowerData;
  }

  /**
   * Transit data, typed for the template.
   * @param d The widget's data.
   * @returns The departures.
   */
  protected asTransit(d: WidgetData): TransitData {
    return d.data as TransitData;
  }

  /**
   * Waste data, typed for the template.
   * @param d The widget's data.
   * @returns The pickups.
   */
  protected asWaste(d: WidgetData): WasteData {
    return d.data as WasteData;
  }
}
