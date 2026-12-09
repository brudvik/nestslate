import { ChangeDetectionStrategy, Component, OnInit, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { ConnectedDevice } from '../../core/devices/devices-api';

/** What can be set for one display. */
export interface DeviceSettings {
  /** Its name. */
  name: string;
  /** `nb`, `en`, or `null` for the family's language. */
  locale: string | null;
  /** An IANA time zone, or `null` for the family's. */
  timeZone: string | null;
}

/** IANA time zones the browser knows, so the list matches what displays understand. */
const TIME_ZONES: readonly string[] = (Intl as { supportedValuesOf?: (key: string) => string[] }).supportedValuesOf?.('timeZone') ?? ['Europe/Oslo', 'UTC'];

/**
 * A display's own name, language and time zone, for example a screen at a cabin abroad or in an English-speaking
 * room. Empty choices follow the family. The display switches as soon as it is saved.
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
      <div class="buttons">
        <button class="ns-button" type="submit" [disabled]="busy() || !name().trim()">{{ t('devices.save') }}</button>
        <button class="ns-button secondary" type="button" (click)="cancelled.emit()">{{ t('devices.cancel') }}</button>
      </div>
    </form>
  `,
  styles: `
    form { display: grid; grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)); gap: 10px; align-items: end; width: 100%;
      padding: 12px; border-radius: var(--ns-radius-small); background: var(--ns-primary-soft); }
    .buttons { display: flex; gap: 8px; }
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

  /** Emitted to close without saving. */
  readonly cancelled = output<void>();

  /** The name being edited. */
  protected readonly name = signal('');

  /** The language chosen; empty for the family's. */
  protected readonly locale = signal('');

  /** The time zone chosen; empty for the family's. */
  protected readonly timeZone = signal('');

  /** The time zones to choose from. */
  protected readonly zones = TIME_ZONES;

  /** Starts from the display's current settings. */
  ngOnInit(): void {
    const d = this.device();
    this.name.set(d.name);
    this.locale.set(d.locale ?? '');
    this.timeZone.set(d.timeZone ?? '');
  }

  /** Emits the settings; empty choices mean «follow the family». */
  protected save(): void {
    this.saved.emit({ name: this.name().trim(), locale: this.locale() || null, timeZone: this.timeZone() || null });
  }
}
