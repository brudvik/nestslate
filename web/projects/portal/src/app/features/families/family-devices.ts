import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { ConnectedDevice, DevicesApi } from '../../core/devices/devices-api';
import { errorKey } from '../../core/http/api-error';

/**
 * The family's connected displays, with «Disconnect» where allowed (administrators: all; members: their own).
 * Disconnecting takes effect at once: the display locks and shows a new code.
 */
@Component({
  selector: 'ns-family-devices',
  imports: [DatePipe, RouterLink, TranslocoDirective],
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
            </span>
            @if (d.canRevoke) {
              <button class="ns-button danger" type="button" [disabled]="busy()" (click)="revoke(d)">{{ t('devices.revoke') }}</button>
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

  /** The family. */
  readonly familyId = input.required<string>();

  /** Its connected displays. */
  protected readonly devices = signal<ConnectedDevice[]>([]);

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

  private async load(): Promise<void> {
    this.devices.set(await this.api.list(this.familyId()));
    this.loaded.set(true);
  }
}
