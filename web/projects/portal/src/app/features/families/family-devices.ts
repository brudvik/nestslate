import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { DashboardSummary, DashboardsApi } from '../../core/dashboards/dashboards-api';
import { ConnectedDevice, DevicesApi } from '../../core/devices/devices-api';
import { errorKey } from '../../core/http/api-error';
import { DeviceSettings, DeviceSettingsForm } from './device-settings';

/**
 * The family's connected displays, with board, settings (name, language, time zone) and «Disconnect» where allowed
 * (administrators: all; members: their own).
 * Disconnecting takes effect at once: the display locks and shows a new code.
 */
@Component({
  selector: 'ns-family-devices',
  imports: [DatePipe, FormsModule, RouterLink, TranslocoDirective, DeviceSettingsForm],
  template: `
    <section class="card" *transloco="let t">
      <h2>{{ t('devices.title', { count: devices().length }) }}</h2>
      @if (loaded() && !devices().length) {
        <p class="muted">{{ t('devices.none') }}</p>
      }
      <ul>
        @for (d of devices(); track d.id) {
          <li>
            <span class="who">
              <strong>{{ d.name }}</strong>
              <small>{{ t('devices.pairedBy', { name: d.pairedBy, date: (d.pairedAtUtc | date: 'mediumDate') }) }} ·
                {{ t('devices.lastSeen', { time: (d.lastSeenUtc | date: 'short') }) }}</small>
              @if (d.locale || d.timeZone) {
                <small>{{ t('devices.own', { language: d.locale ?? '—', zone: d.timeZone ?? '—' }) }}</small>
              }
            </span>
            @if (d.canRevoke) {
              <select [attr.aria-label]="t('devices.board', { name: d.name })" [disabled]="busy()"
                [ngModel]="d.dashboardId ?? ''" (ngModelChange)="choose(d, $event)">
                <option value="">{{ t('devices.noBoard') }}</option>
                @for (b of boards(); track b.id) {
                  <option [value]="b.id">{{ b.name }}</option>
                }
              </select>
              <button class="ns-button secondary" type="button" [attr.aria-expanded]="editing() === d.id"
                (click)="editing.set(editing() === d.id ? null : d.id)">{{ t('devices.settings') }}</button>
              <button class="ns-button danger" type="button" [disabled]="busy()" (click)="revoke(d)">{{ t('devices.revoke') }}</button>
            }
            @if (editing() === d.id) {
              <ns-device-settings [device]="d" [busy]="busy()" (saved)="configure(d, $event)" (cancelled)="editing.set(null)" />
            }
          </li>
        }
      </ul>
      <a class="ns-button secondary" routerLink="/connect">{{ t('devices.connect') }}</a>
      @if (error(); as key) {
        <p class="ns-error" role="alert">{{ t(key) }}</p>
      }
    </section>
  `,
  styles: `
    .card { display: flex; flex-direction: column; gap: 12px; align-items: flex-start; padding: 22px; border: 1px solid var(--ns-line);
      border-radius: var(--ns-radius); background: var(--ns-surface); }
    h2 { font-size: 20px; }
    ul { list-style: none; margin: 0; padding: 0; align-self: stretch; }
    select { width: auto; max-width: 14em; }
    li { display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; padding: 10px 0;
      border-bottom: 1px solid var(--ns-line); }
    .who { display: flex; flex-direction: column; }
    small, .muted { color: var(--ns-muted); }
    .muted { margin: 0; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyDevices implements OnInit {
  private readonly api = inject(DevicesApi);
  private readonly dashboards = inject(DashboardsApi);

  /** The family. */
  readonly familyId = input.required<string>();

  /** Its connected displays. */
  protected readonly devices = signal<ConnectedDevice[]>([]);

  /** The family's boards, to choose from. */
  protected readonly boards = signal<DashboardSummary[]>([]);

  /** The display whose settings are open, or `null`. */
  protected readonly editing = signal<string | null>(null);

  /** Whether the list has loaded once. */
  protected readonly loaded = signal(false);

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads the list. */
  async ngOnInit(): Promise<void> {
    try {
      await this.load();
    } catch (e) {
      this.error.set(errorKey(e));
    }
  }

  /**
   * Disconnects a display.
   * @param device The display.
   */
  protected async revoke(device: ConnectedDevice): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.api.revoke(this.familyId(), device.id);
      await this.load();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }

  /**
   * Chooses the board a display shows; it switches at once.
   * @param device The display.
   * @param dashboardId The board, or an empty string for none.
   */
  protected async choose(device: ConnectedDevice, dashboardId: string): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.dashboards.choose(this.familyId(), device.id, dashboardId || null);
      await this.load();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }

  /**
   * Saves a display's name, language and time zone; it redraws at once.
   * @param device The display.
   * @param settings The new settings.
   */
  protected async configure(device: ConnectedDevice, settings: DeviceSettings): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.api.configure(this.familyId(), device.id, settings);
      this.editing.set(null);
      await this.load();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }

  private async load(): Promise<void> {
    const [devices, boards] = await Promise.all([this.api.list(this.familyId()), this.dashboards.list(this.familyId())]);
    this.boards.set(boards);
    this.devices.set(devices);
    this.loaded.set(true);
  }
}
