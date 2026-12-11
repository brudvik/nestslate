import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { BoardWidget } from './board-layout';
import { CalendarWidget } from './calendar-widget';
import { ClockWidget } from './clock-widget';
import { PowerPlan, powerPlan } from './power-plan';
import { PowerWidget } from './power-widget';
import { TransitWidget } from './transit-widget';
import { WasteWidget } from './waste-widget';
import { WeatherWidget } from './weather-widget';
import { MessagesWidget } from './messages-widget';
import { OccasionsWidget } from './occasions-widget';
import { ShoppingWidget } from './shopping-widget';
import { TasksWidget } from './tasks-widget';
import { PhotosData, PhotosWidget } from './photos-widget';
import { SmartHomeData, SmartHomeWidget } from './smart-home-widget';
import { NewsData, NewsWidget } from './news-widget';
import { KitchenTimerWidget } from './kitchen-timer-widget';
import { MenuData, MenuWidget } from './menu-widget';
import { MessagesData, OccasionsData, ShoppingData, TasksData } from './family-data';
import { CalendarData, PowerData, TransitData, WasteData, WeatherData, WidgetData, statusKey } from './widget-data';

/**
 * What one widget shows inside its tile: the clock, or a source widget drawn from its data, or why there is no data
 * yet (waiting, no source chosen, the site administrator has not set the source up, or the fetch error). The screen
 * and Studio's canvas both use it, so Studio shows a board exactly as a screen will.
 */
@Component({
  selector: 'nsw-widget-content',
  imports: [TranslocoDirective, ClockWidget, WeatherWidget, CalendarWidget, WasteWidget, PowerWidget, TransitWidget, MessagesWidget, OccasionsWidget, ShoppingWidget, TasksWidget, PhotosWidget, SmartHomeWidget, NewsWidget, KitchenTimerWidget, MenuWidget],
  template: `
    <ng-container *transloco="let t">
      @let d = data();
    @if (w().kind === 'clock') {
      <nsw-clock-widget [settings]="w().settings" [timeZone]="timeZone()" [locale]="locale()" />
    } @else if (w().kind === 'timer') {
      <nsw-kitchen-timer-widget [id]="w().id" [settings]="w().settings" />
    } @else if (d?.data) {
      @switch (w().kind) {
        @case ('weather') {
          <nsw-weather-widget [data]="asWeather(d)" [placeName]="placeName()" [width]="w().width" [height]="w().height"
            [timeZone]="timeZone()" [locale]="locale()" />
        }
        @case ('calendar') {
          <nsw-calendar-widget [data]="asCalendar(d)" [width]="w().width" [height]="w().height" [timeZone]="timeZone()" [locale]="locale()" />
        }
        @case ('waste') {
          <nsw-waste-widget [data]="asWaste(d)" [height]="w().height" [timeZone]="timeZone()" [locale]="locale()" />
        }
        @case ('power') {
          <nsw-power-widget [data]="asPower(d)" [includeVat]="w().settings['includeVat'] !== false" [plan]="plan(w().settings['plan'])" [width]="w().width" [height]="w().height"
            [timeZone]="timeZone()" [locale]="locale()" />
        }
        @case ('messages') {
          <nsw-messages-widget [data]="asMessages(d)" [height]="w().height" [timeZone]="timeZone()" [locale]="locale()" />
        }
        @case ('menu') {
          <nsw-menu-widget [data]="asMenu(d)" [height]="w().height" [timeZone]="timeZone()" [locale]="locale()" />
        }
        @case ('occasions') {
          <nsw-occasions-widget [data]="asOccasions(d)" [height]="w().height" [timeZone]="timeZone()" [locale]="locale()" />
        }
        @case ('shopping') {
          <nsw-shopping-widget [data]="asShopping(d)" [width]="w().width" [height]="w().height" />
        }
        @case ('tasks') {
          <nsw-tasks-widget [data]="asTasks(d)" [height]="w().height" [showStars]="w().settings['stars'] !== false" />
        }
        @case ('photos') {
          <nsw-photos-widget [data]="asPhotos(d)" [seconds]="seconds(w().settings['seconds'])" [fit]="w().settings['fit'] === 'contain' ? 'contain' : 'cover'" />
        }
        @case ('smartHome') {
          <nsw-smart-home-widget [data]="asSmartHome(d)" [height]="w().height" />
        }
        @case ('news') {
          <nsw-news-widget [data]="asNews(d)" [width]="w().width" [height]="w().height" [showQr]="w().settings['qr'] !== false"
            [timeZone]="timeZone()" [locale]="locale()" />
        }
        @case ('transit') {
          <nsw-transit-widget [data]="asTransit(d)" [width]="w().width" [height]="w().height" [timeZone]="timeZone()" [locale]="locale()" />
        }
      }
    } @else {
      <p class="waiting">{{ t(statusKey(d?.status ?? 'waiting')) }}</p>
    }
    </ng-container>
  `,
  styles: `
    /* Fills the tile's body itself: the tile's styles cannot reach projected content. */
    :host { flex: 1; display: flex; flex-direction: column; min-height: 0; }
    :host > * { flex: 1; min-height: 0; }
    .waiting { flex: none; margin: auto; text-align: center; font-size: 0.85em; color: color-mix(in srgb, var(--ns-dark-text) 50%, transparent); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WidgetContent {
  /** The widget. */
  readonly w = input.required<BoardWidget>({ alias: 'widget' });

  /** Its data, for widgets that use a source. */
  readonly data = input<WidgetData | undefined>(undefined);

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  /** The translation key of a status, for the template. */
  protected readonly statusKey = statusKey;

  /**
   * The place name a weather widget was given in Studio.
   * @returns The name, or nothing.
   */
  protected placeName(): string | null {
    const name = this.w().settings['placeName'];
    return typeof name === 'string' ? name : null;
  }

  /**
   * Weather data, typed for the template.
   * @param d The widget's data.
   * @returns The forecast.
   */
  protected asWeather(d: WidgetData | undefined): WeatherData {
    return d?.data as WeatherData;
  }

  /**
   * Calendar data, typed for the template.
   * @param d The widget's data.
   * @returns The events.
   */
  protected asCalendar(d: WidgetData | undefined): CalendarData {
    return d?.data as CalendarData;
  }

  /**
   * A power widget's plan, from its settings.
   * @param value The `plan` setting.
   * @returns The plan.
   */
  protected plan(value: unknown): PowerPlan {
    return powerPlan(value);
  }

  /**
   * Power data, typed for the template.
   * @param d The widget's data.
   * @returns The prices.
   */
  protected asPower(d: WidgetData | undefined): PowerData {
    return d?.data as PowerData;
  }

  /**
   * Transit data, typed for the template.
   * @param d The widget's data.
   * @returns The departures.
   */
  protected asTransit(d: WidgetData | undefined): TransitData {
    return d?.data as TransitData;
  }

  /**
   * Messages, typed for the template.
   * @param d The widget's data.
   * @returns The messages.
   */
  protected asMessages(d: WidgetData | undefined): MessagesData {
    return d?.data as MessagesData;
  }

  /**
   * Occasions, typed for the template.
   * @param d The widget's data.
   * @returns The birthdays and countdowns.
   */
  protected asOccasions(d: WidgetData | undefined): OccasionsData {
    return d?.data as OccasionsData;
  }

  /**
   * A shopping list, typed for the template.
   * @param d The widget's data.
   * @returns What is left.
   */
  protected asShopping(d: WidgetData | undefined): ShoppingData {
    return d?.data as ShoppingData;
  }

  /**
   * The family's photos, typed for the template.
   * @param d The widget's data.
   * @returns The photos.
   */
  protected asPhotos(d: WidgetData | undefined): PhotosData {
    return d?.data as PhotosData;
  }

  /**
   * The photo widget's time per photo: a number from the settings, or 30 seconds.
   * @param value The stored setting.
   * @returns Seconds.
   */
  protected seconds(value: unknown): number {
    return typeof value === 'number' && value >= 5 ? value : 30;
  }

  /**
   * A task list, typed for the template.
   * @param d The widget's data.
   * @returns Each member's progress.
   */
  protected asTasks(d: WidgetData | undefined): TasksData {
    return d?.data as TasksData;
  }

  /**
   * Waste data, typed for the template.
   * @param d The widget's data.
   * @returns The pickups.
   */
  protected asWaste(d: WidgetData | undefined): WasteData {
    return d?.data as WasteData;
  }

  /**
   * Smart-home data, typed for the template.
   * @param d The widget's data.
   * @returns The entities.
   */
  protected asSmartHome(d: WidgetData | undefined): SmartHomeData {
    return d?.data as SmartHomeData;
  }

  /**
   * News data, typed for the template.
   * @param d The widget's data.
   * @returns The headlines.
   */
  protected asNews(d: WidgetData | undefined): NewsData {
    return d?.data as NewsData;
  }

  /**
   * The dinner plan, typed for the template.
   * @param d The widget's data.
   * @returns The dinners.
   */
  protected asMenu(d: WidgetData | undefined): MenuData {
    return d?.data as MenuData;
  }
}
