import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { DevicesApi, PairingRequest } from '../../core/devices/devices-api';
import { errorKey } from '../../core/http/api-error';
import { PageHeader } from '../../shared/page-header';
import { LocalDatePipe } from '../../shared/local-date.pipe';

/**
 * Connects a display (`/connect` and `/connect/:code`): the QR code opens this page with the code; it can also be
 * typed. The page shows the code and what the display reported, so the person can check it is the screen in front
 * of them before choosing the family and a name.
 */
@Component({
  selector: 'ns-connect-page',
  imports: [LocalDatePipe, FormsModule, RouterLink, TranslocoDirective, PageHeader],
  templateUrl: './connect.page.html',
  styleUrl: './connect.page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConnectPage implements OnInit {
  private readonly api = inject(DevicesApi);
  private readonly router = inject(Router);

  /** The code from the route, if the QR code was scanned. */
  readonly code = input<string>();

  /** The code being typed. */
  protected readonly typed = signal('');

  /** The request found for the code. */
  protected readonly request = signal<PairingRequest | null>(null);

  /** The chosen family. */
  protected readonly familyId = signal('');

  /** The display's name. */
  protected readonly name = signal('');

  /** Whether the person confirmed the code matches the screen. */
  protected readonly matches = signal(false);

  /** The family the display was connected to, once done. */
  protected readonly connectedTo = signal<string | null>(null);

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Looks up a scanned code. */
  async ngOnInit(): Promise<void> {
    const code = this.code();
    if (code) {
      this.typed.set(code);
      await this.lookUp();
    }
  }

  /** Looks up the typed code. */
  protected lookUp(): Promise<void> {
    return this.run(async () => {
      const request = await this.api.request(this.typed().trim());
      this.request.set(request);
      if (request.families.length === 1) this.familyId.set(request.families[0].id);
      if (request.problem) this.error.set(`errors.${request.problem}`);
    });
  }

  /** Connects the display. */
  protected approve(): Promise<void> {
    const request = this.request();
    if (!request) return Promise.resolve();
    return this.run(async () => {
      await this.api.approve(request.code, this.familyId(), this.name().trim());
      this.connectedTo.set(this.familyId());
    });
  }

  /** Back to the start, for another display. */
  protected reset(): Promise<boolean> {
    return this.router.navigateByUrl('/connect').then(() => {
      this.request.set(null);
      this.typed.set('');
      this.name.set('');
      this.matches.set(false);
      this.connectedTo.set(null);
      this.error.set(null);
      return true;
    });
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await action();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
