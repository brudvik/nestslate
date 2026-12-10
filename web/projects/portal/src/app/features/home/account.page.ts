import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionService } from '../../core/auth/session.service';
import { LanguagePicker } from '../../shared/language-picker';
import { PageHeader } from '../../shared/page-header';
import { PasskeyList } from './passkey-list';

/** My account (`/account`): who I am, my language and my passkeys. */
@Component({
  selector: 'ns-account-page',
  imports: [TranslocoDirective, LanguagePicker, PageHeader, PasskeyList],
  template: `
    <section class="ns-view" *transloco="let t">
      <ns-page-header [heading]="t('nav.account')" [context]="session.me()?.displayName ?? null" />
      <div class="ns-view-body">
        <div class="ns-split reverse">
          <ns-passkey-list />
          <section class="ns-panel">
            <header class="ns-panel-head"><h2>{{ t('account.profile') }}</h2></header>
            <div class="ns-panel-body">
              <dl>
                <dt>{{ t('account.name') }}</dt><dd>{{ session.me()?.displayName }}</dd>
                <dt>{{ t('account.email') }}</dt><dd>{{ session.me()?.email }}</dd>
              </dl>
              <span class="label">{{ t('language.label') }}</span>
              <ns-language-picker />
            </div>
          </section>
        </div>
      </div>
    </section>
  `,
  styles: `
    :host { display: contents; }
    dl { display: grid; grid-template-columns: auto 1fr; gap: 8px 16px; margin: 0; }
    dt, .label { color: var(--ns-muted); font-size: 14px; }
    dd { margin: 0; overflow-wrap: anywhere; }
    ns-language-picker { align-self: flex-start; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountPage {
  /** The session, read by the template. */
  protected readonly session = inject(SessionService);
}
