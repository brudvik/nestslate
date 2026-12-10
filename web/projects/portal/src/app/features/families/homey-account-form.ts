import { ChangeDetectionStrategy, Component, inject, input, linkedSignal, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { HOMEY_CALLBACK_PATH, SmartHomeApi } from '../../core/smart-home/smart-home-api';

/**
 * Connects a Homey through an Athom account, for Homeys without local API keys (Homey Pro Early 2019). The
 * administrator makes an API client in Homey Developer Tools with this page's callback address, enters its id and
 * secret here, and is sent to Athom to sign in. The secret goes to the server once, never into an address.
 */
@Component({
  selector: 'ns-homey-account-form',
  imports: [FormsModule, TranslocoDirective],
  template: `
    <form class="ns-form" *transloco="let t" (ngSubmit)="start()">
      <p class="ns-hint">{{ t('smartHome.account.steps') }}</p>
      <div>
        <label for="homey-callback">{{ t('smartHome.account.callback') }}</label>
        <input id="homey-callback" readonly [value]="callback" (focus)="$any($event.target).select()" />
      </div>
      <div>
        <label for="homey-account-url">{{ t('smartHome.url') }}</label>
        <input id="homey-account-url" name="url" type="url" required autocomplete="off" data-1p-ignore data-lpignore="true" maxlength="200"
          [placeholder]="t('smartHome.Homey.urlPlaceholder')" [ngModel]="url()" (ngModelChange)="url.set($event)" />
      </div>
      <div>
        <label for="homey-client-id">{{ t('smartHome.account.clientId') }}</label>
        <input id="homey-client-id" name="clientId" required autocomplete="off" data-1p-ignore data-lpignore="true" maxlength="200"
          [ngModel]="clientId()" (ngModelChange)="clientId.set($event)" />
      </div>
      <div>
        <label for="homey-client-secret">{{ t('smartHome.account.clientSecret') }}</label>
        <input id="homey-client-secret" name="clientSecret" type="text" class="secret" required autocomplete="off" spellcheck="false"
          data-1p-ignore data-lpignore="true" maxlength="200" [ngModel]="secret()" (ngModelChange)="secret.set($event)" />
      </div>
      <button class="ns-button" type="submit" [disabled]="busy() || !url().trim() || !clientId().trim() || !secret().trim()">
        {{ t('smartHome.account.signIn') }}
      </button>
      @if (error(); as key) {
        <p class="ns-error" role="alert">{{ t(key) }}</p>
      }
    </form>
  `,
  styles: `
    .secret { -webkit-text-security: disc; }
    .ns-button { align-self: flex-start; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomeyAccountForm {
  private readonly api = inject(SmartHomeApi);

  /** The family. */
  readonly familyId = input.required<string>();

  /** The address to fill in, such as the saved one. */
  readonly baseUrl = input('');

  /** The callback to register on the API client: this portal's own page. */
  protected readonly callback = `${location.origin}${HOMEY_CALLBACK_PATH}`;

  /** The Homey's address, starting from the one given. */
  protected readonly url = linkedSignal(() => this.baseUrl());

  /** The API client. */
  protected readonly clientId = signal('');

  /** Its secret. */
  protected readonly secret = signal('');

  /** Whether the request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Sends what was entered to the server, then goes to Athom to sign in. */
  protected async start(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const url = await this.api.startHomeyLogin(this.familyId(), {
        baseUrl: this.url().trim(), clientId: this.clientId().trim(), clientSecret: this.secret().trim(), redirectUri: this.callback,
      });
      this.secret.set('');
      location.assign(url);
    } catch (e) {
      this.error.set(errorKey(e));
      this.busy.set(false);
    }
  }
}
