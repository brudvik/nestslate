import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { AuthApi, Passkey } from '../../core/auth/auth-api';
import { SessionService } from '../../core/auth/session.service';
import { createPasskey } from '../../core/auth/webauthn';
import { errorKey } from '../../core/http/api-error';
import { LocalDatePipe } from '../../shared/local-date.pipe';

/** The signed-in account's passkeys: list, add one on this device, remove. */
@Component({
  selector: 'ns-passkey-list',
  imports: [LocalDatePipe, FormsModule, TranslocoDirective],
  templateUrl: './passkey-list.html',
  styles: `
    :host { display: flex; flex-direction: column; min-height: 0; }
    :host > .ns-panel { flex: 1; }
    .list { flex: 1; min-height: 0; overflow-y: auto; }
    .lead { padding: 14px 18px 4px; }
    .add input { flex: 1; }
    .problem { margin: 0 18px 14px; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PasskeyList implements OnInit {
  private readonly api = inject(AuthApi);
  private readonly session = inject(SessionService);

  /** The registered passkeys. */
  protected readonly passkeys = signal<Passkey[]>([]);

  /** Name for the next passkey. */
  protected readonly name = signal('');

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads the list. */
  async ngOnInit(): Promise<void> {
    await this.run(async () => this.passkeys.set(await this.api.passkeys()));
  }

  /** Creates a passkey on this device and stores it. */
  protected add(): Promise<void> {
    return this.run(async () => {
      const credential = await createPasskey(await this.api.passkeyCreationOptions());
      await this.api.addPasskey(credential, this.name().trim());
      this.name.set('');
      this.passkeys.set(await this.api.passkeys());
      await this.session.refreshMe();
    });
  }

  /**
   * Removes a passkey (the API refuses the last one when it is the only way in).
   * @param passkey The passkey to remove.
   */
  protected remove(passkey: Passkey): Promise<void> {
    return this.run(async () => {
      await this.api.removePasskey(passkey.id);
      this.passkeys.set(await this.api.passkeys());
      await this.session.refreshMe();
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
