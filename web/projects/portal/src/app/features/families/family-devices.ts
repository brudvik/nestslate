import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { DashboardSummary, DashboardsApi } from '../../core/dashboards/dashboards-api';
import { ConnectedDevice, DevicesApi } from '../../core/devices/devices-api';
import { errorKey } from '../../core/http/api-error';
import { Icon } from '../../shared/icon';
import { PageHeader } from '../../shared/page-header';
import { DeviceRotation, RotationSetting } from './device-rotation';
import { DeviceSettings, DeviceSettingsForm } from './device-settings';
import { FamilyContext } from './family-context';
import { LocalDatePipe } from '../../shared/local-date.pipe';

/** How long a screen is marked new, so a family notices one nobody expected and can disconnect it. */
const NEW_FOR_MS = 7 * 86_400_000;

/**
 * A family's displays (`/families/:id/screens`): the list on the left, and for the chosen one its board, settings
 * (name, language, time zone) and «Disconnect» where allowed (administrators: all; members: their own).
 * Disconnecting takes effect at once: the display locks and shows a new code.
 */
@Component({
  selector: 'ns-family-devices',
  imports: [LocalDatePipe, FormsModule, RouterLink, TranslocoDirective, DeviceRotation, DeviceSettingsForm, Icon, PageHeader],
  templateUrl: './family-devices.html',
  styles: `
    :host { display: contents; }
    .list { flex: 1; min-height: 0; overflow-y: auto; }
    .ns-rows > li { padding: 0; }
    .row { display: flex; align-items: center; gap: 14px; width: 100%; min-height: 64px; padding: 10px 18px; border: 0;
      background: none; color: inherit; font: inherit; text-align: left; cursor: pointer; }
    .row ns-icon { color: var(--ns-muted); }
    .new { margin-left: 6px; padding: 1px 7px; border-radius: 999px; background: var(--ns-orange); color: var(--ns-navy);
      font-size: 11px; font-weight: 800; vertical-align: middle; }
    .shared { margin-left: 6px; padding: 1px 7px; border-radius: 999px; box-shadow: inset 0 0 0 1px var(--ns-line); color: var(--ns-muted);
      font-size: 11px; font-weight: 700; vertical-align: middle; }
    .check { display: flex; align-items: flex-start; gap: 10px; margin: 0; font-weight: 500; cursor: pointer; }
    .check input { width: auto; min-height: 0; margin-top: 3px; }
    .check small { display: block; margin-top: 2px; font-weight: 400; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyDevices implements OnInit {
  private readonly api = inject(DevicesApi);
  private readonly dashboards = inject(DashboardsApi);

  /** The family, read by the template. */
  protected readonly context = inject(FamilyContext);

  /** Its connected displays. */
  protected readonly devices = signal<ConnectedDevice[]>([]);

  /** The family's boards, to choose from. */
  protected readonly boards = signal<DashboardSummary[]>([]);

  /** The display chosen in the list, or `null` for the first. */
  protected readonly selectedId = signal<string | null>(null);

  /** The display shown on the right. */
  protected readonly selected = computed<ConnectedDevice | null>(() => {
    const devices = this.devices();
    return devices.find((d) => d.id === this.selectedId()) ?? (devices.length ? devices[0] : null);
  });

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
      await this.api.revoke(this.context.id(), device.id);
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
      await this.dashboards.choose(this.context.id(), device.id, dashboardId || null);
      await this.load();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }

  /**
   * Marks a display as standing in a shared space, or not; private widgets go or come back at once.
   * @param device The display.
   * @param shared Whether guests can see it.
   */
  protected async share(device: ConnectedDevice, shared: boolean): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.api.setSharedSpace(this.context.id(), device.id, shared);
      await this.load();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }

  /**
   * Lets a display switch lights and plugs in the smart home, or not; it takes effect at once.
   * @param device The display.
   * @param allow Whether it may.
   */
  protected async control(device: ConnectedDevice, allow: boolean): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.api.setControl(this.context.id(), device.id, allow);
      await this.load();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }

  /**
   * Saves which boards a display takes turns between; it switches at once.
   * @param device The display.
   * @param rotation The boards and the time each stays on screen.
   */
  protected async rotate(device: ConnectedDevice, rotation: RotationSetting): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.api.setRotation(this.context.id(), device.id, rotation.boards, rotation.seconds);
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
      await this.api.configure(this.context.id(), device.id, { name: settings.name, locale: settings.locale, timeZone: settings.timeZone });
      await this.api.setNight(this.context.id(), device.id, settings.night);
      await this.load();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }

  /**
   * Whether a screen was paired within the last week.
   * @param device The screen.
   * @returns Whether it is marked new.
   */
  protected isNew(device: ConnectedDevice): boolean {
    return Date.now() - Date.parse(device.pairedAtUtc) < NEW_FOR_MS;
  }

  /**
   * The name of a board.
   * @param id The board, or `null`.
   * @returns Its name, or `null` when none is chosen.
   */
  protected boardName(id: string | null): string | null {
    return this.boards().find((b) => b.id === id)?.name ?? null;
  }

  private async load(): Promise<void> {
    const [devices, boards] = await Promise.all([this.api.list(this.context.id()), this.dashboards.list(this.context.id())]);
    this.boards.set(boards);
    this.devices.set(devices);
    this.loaded.set(true);
  }
}
