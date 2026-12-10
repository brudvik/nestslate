import { ChangeDetectionStrategy, Component, OnInit, computed, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { ConnectedDevice, NightMode, NightSetting, clockTime, minutesOf } from '../../core/devices/devices-api';

/** What can be set for one display. */
export interface DeviceSettings {
  /** Its name. */
  name: string;
  /** `nb`, `en`, or `null` for the family's language. */
  locale: string | null;
  /** An IANA time zone, or `null` for the family's. */
  timeZone: string | null;
  /** What it does at night, and when. */
  night: NightSetting;
}

/**
 * A time rounded down to the half hour, so a stored time always matches a choice in the list.
 * @param minutes Minutes after midnight.
 * @returns The half hour.
 */
function halfHour(minutes: number): number {
  return Math.floor(minutes / 30) * 30;
}

/** IANA time zones the browser knows, so the list matches what displays understand. */
const TIME_ZONES: readonly string[] = (Intl as { supportedValuesOf?: (key: string) => string[] }).supportedValuesOf?.('timeZone') ?? ['Europe/Oslo', 'UTC'];

/**
 * A display's own name, language and time zone, for example a screen at a cabin abroad or in an English-speaking
 * room, and what it does at night (dim the board, or only a dim clock). Empty choices follow the family. The display
 * switches as soon as it is saved.
 */
@Component({
  selector: 'ns-device-settings',
  imports: [FormsModule, TranslocoDirective],
  template: `
    <form *transloco="let t" (ngSubmit)="save()">
      <div>
        <label [for]="'device-name-' + device().id">{{ t('devices.name') }}</label>
        <input [id]="'device-name-' + device().id" name="name" maxlength="80" required [ngModel]="name()" (ngModelChange)="name.set($event)" />
      </div>
      <div>
        <label [for]="'device-locale-' + device().id">{{ t('devices.language') }}</label>
        <select [id]="'device-locale-' + device().id" name="locale" [ngModel]="locale()" (ngModelChange)="locale.set($event)">
          <option value="">{{ t('devices.familyChoice') }}</option>
          <option value="nb">{{ t('devices.languageNb') }}</option>
          <option value="en">{{ t('devices.languageEn') }}</option>
        </select>
      </div>
      <div>
        <label [for]="'device-zone-' + device().id">{{ t('devices.timeZone') }}</label>
        <select [id]="'device-zone-' + device().id" name="timeZone" [ngModel]="timeZone()" (ngModelChange)="timeZone.set($event)">
          <option value="">{{ t('devices.familyChoice') }}</option>
          @for (z of zones; track z) { <option [value]="z">{{ z }}</option> }
        </select>
      </div>
      <div>
        <label [for]="'device-night-' + device().id">{{ t('devices.night') }}</label>
        <select [id]="'device-night-' + device().id" name="night" [ngModel]="nightMode()" (ngModelChange)="nightMode.set($event)">
          <option value="Off">{{ t('devices.nightOff') }}</option>
          <option value="Dim">{{ t('devices.nightDim') }}</option>
          <option value="Clock">{{ t('devices.nightClock') }}</option>
        </select>
      </div>
      @if (nightMode() !== 'Off') {
        <div class="times">
          <div>
            <label [for]="'device-night-start-' + device().id">{{ t('devices.nightFrom') }}</label>
            <select [id]="'device-night-start-' + device().id" name="nightStart" [ngModel]="nightStart()" (ngModelChange)="nightStart.set($event)">
              @for (time of times; track time) { <option [value]="time">{{ time }}</option> }
            </select>
          </div>
          <div>
            <label [for]="'device-night-end-' + device().id">{{ t('devices.nightTo') }}</label>
            <select [id]="'device-night-end-' + device().id" name="nightEnd" [ngModel]="nightEnd()" (ngModelChange)="nightEnd.set($event)">
              @for (time of times; track time) { <option [value]="time">{{ time }}</option> }
            </select>
          </div>
        </div>
        <p class="ns-hint">{{ t('devices.nightHint') }}</p>
      }
      <button class="ns-button" type="submit" [disabled]="busy() || !name().trim() || !nightValid()">{{ t('devices.save') }}</button>
    </form>
  `,
  styles: `
    form { display: flex; flex-direction: column; gap: 12px; }
    label { margin-bottom: 4px; }
    .ns-button { align-self: flex-start; }
    .times { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
    .ns-hint { margin: 0; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DeviceSettingsForm implements OnInit {
  /** The display. */
  readonly device = input.required<ConnectedDevice>();

  /** Whether a save is running. */
  readonly busy = input(false);

  /** Emitted with the new settings. */
  readonly saved = output<DeviceSettings>();


  /** The name being edited. */
  protected readonly name = signal('');

  /** The language chosen; empty for the family's. */
  protected readonly locale = signal('');

  /** The time zone chosen; empty for the family's. */
  protected readonly timeZone = signal('');

  /** What the display does at night. */
  protected readonly nightMode = signal<NightMode>('Off');

  /** Night starts, `HH:mm`. */
  protected readonly nightStart = signal('22:00');

  /** Night ends, `HH:mm`. */
  protected readonly nightEnd = signal('06:00');

  /** Whether the night times can be saved: two different times, unless night is off. */
  protected readonly nightValid = computed(() => {
    if (this.nightMode() === 'Off') return true;
    const start = minutesOf(this.nightStart());
    const end = minutesOf(this.nightEnd());
    return start !== null && end !== null && start !== end;
  });

  /**
   * Night times to choose from, every half hour, written 24-hour as in both languages here (a time input would follow
   * the browser's own language and could show AM/PM).
   */
  protected readonly times = Array.from({ length: 48 }, (_, i) => clockTime(i * 30));

  /** The time zones to choose from. */
  protected readonly zones = TIME_ZONES;

  /** Starts from the display's current settings. */
  ngOnInit(): void {
    const d = this.device();
    this.name.set(d.name);
    this.locale.set(d.locale ?? '');
    this.timeZone.set(d.timeZone ?? '');
    this.nightMode.set(d.night?.mode ?? 'Off');
    this.nightStart.set(clockTime(halfHour(d.night?.startMinute ?? 22 * 60)));
    this.nightEnd.set(clockTime(halfHour(d.night?.endMinute ?? 6 * 60)));
  }

  /** Emits the settings; empty choices mean «follow the family». */
  protected save(): void {
    this.saved.emit({
      name: this.name().trim(),
      locale: this.locale() || null,
      timeZone: this.timeZone() || null,
      night: { mode: this.nightMode(), startMinute: minutesOf(this.nightStart()) ?? 22 * 60, endMinute: minutesOf(this.nightEnd()) ?? 6 * 60 },
    });
  }
}
