import { ChangeDetectionStrategy, Component, computed, effect, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { DashboardSummary } from '../../core/dashboards/dashboards-api';
import { ConnectedDevice } from '../../core/devices/devices-api';

/** The boards and time a site saves for a display's rotation. */
export interface RotationSetting {
  /** The other boards, in the order they were ticked. */
  boards: string[];
  /** How long each board stays on screen. */
  seconds: number;
}

/** The times offered, in seconds: short enough for a hallway, long enough for a kitchen. */
export const ROTATION_SECONDS = [15, 30, 60, 120, 300, 600, 1800, 3600] as const;

/** At most this many boards take turns after the main one. */
export const MAX_ROTATION = 4;

/**
 * Lets a display take turns between its main board and up to four more, each for a chosen time. Boards come on in the
 * order they are ticked. Every screen changes on the same clock, so screens side by side stay in step.
 */
@Component({
  selector: 'ns-device-rotation',
  imports: [FormsModule, TranslocoDirective],
  template: `
    <fieldset class="rotation" *transloco="let t">
      <legend>{{ t('devices.rotation.title') }}</legend>
      @if (!device().dashboardId) {
        <p class="ns-hint">{{ t('devices.rotation.needsBoard') }}</p>
      } @else if (!others().length) {
        <p class="ns-hint">{{ t('devices.rotation.noOthers') }}</p>
      } @else {
        <p class="ns-hint">{{ t('devices.rotation.hint') }}</p>
        <ul>
          @for (b of others(); track b.id) {
            <li>
              <label class="row">
                <input type="checkbox" [checked]="chosen().includes(b.id)" [disabled]="busy() || (!chosen().includes(b.id) && full())"
                  (change)="toggle(b.id)" />
                <span class="name">{{ b.name }}</span>
                @if (chosen().includes(b.id)) { <small class="turn">{{ t('devices.rotation.turn', { n: chosen().indexOf(b.id) + 2 }) }}</small> }
              </label>
            </li>
          }
        </ul>
        <label for="rotation-seconds">{{ t('devices.rotation.seconds') }}</label>
        <select id="rotation-seconds" [disabled]="busy()" [ngModel]="seconds()" (ngModelChange)="seconds.set(+$event)">
          @for (s of times; track s) { <option [value]="s">{{ t(s < 60 ? 'devices.rotation.secondsValue' : 'devices.rotation.minutesValue', { n: s < 60 ? s : s / 60 }) }}</option> }
        </select>
        <button class="ns-button secondary" type="button" [disabled]="busy() || !changed()" (click)="save()">{{ t('devices.rotation.save') }}</button>
      }
    </fieldset>
  `,
  styles: `
    .rotation { display: flex; flex-direction: column; gap: 8px; margin: 0; padding: 0; border: 0; }
    legend { padding: 0; margin-bottom: 4px; font-weight: 600; }
    ul { list-style: none; margin: 0; padding: 0; display: flex; flex-direction: column; gap: 4px; }
    .row { display: flex; align-items: center; gap: 10px; min-height: 36px; margin: 0; font-size: 15px; font-weight: 500; cursor: pointer; }
    .row input { width: auto; min-height: 0; }
    .name { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .turn { margin-left: auto; font-size: 13px; color: var(--ns-muted); }
    .ns-button { align-self: flex-start; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DeviceRotation {
  /** The display. */
  readonly device = input.required<ConnectedDevice>();

  /** The family's boards. */
  readonly boards = input<DashboardSummary[]>([]);

  /** Whether a request is running. */
  readonly busy = input(false);

  /** Emitted with the rotation to save. */
  readonly saved = output<RotationSetting>();

  /** The times offered, read by the template. */
  protected readonly times = ROTATION_SECONDS;

  /** The boards ticked, in order. */
  protected readonly chosen = signal<string[]>([]);

  /** The time chosen. */
  protected readonly seconds = signal(60);

  /** Boards other than the main one. */
  protected readonly others = computed(() => this.boards().filter((b) => b.id !== this.device().dashboardId));

  /** Whether no more boards can be ticked. */
  protected readonly full = computed(() => this.chosen().length >= MAX_ROTATION);

  /** Whether the form differs from what is saved. */
  protected readonly changed = computed(() =>
    this.seconds() !== this.device().rotationSeconds || this.chosen().join() !== this.device().rotation.join());

  constructor() {
    // A new display, or the same one after saving: start from what is saved.
    effect(() => {
      const d = this.device();
      this.chosen.set([...d.rotation]);
      this.seconds.set(d.rotationSeconds);
    });
  }

  /**
   * Ticks a board on (last in turn) or off.
   * @param id The board.
   */
  protected toggle(id: string): void {
    this.chosen.update((list) => (list.includes(id) ? list.filter((x) => x !== id) : [...list, id]));
  }

  /** Sends the rotation. */
  protected save(): void {
    this.saved.emit({ boards: this.chosen(), seconds: this.seconds() });
  }
}
