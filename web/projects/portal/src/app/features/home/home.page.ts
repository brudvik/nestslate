import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionService } from '../../core/auth/session.service';
import { TopBar } from '../../shared/top-bar';
import { FamilyList } from './family-list';
import { PasskeyList } from './passkey-list';

/** The portal's start page after sign-in: my families (or the Admin link for the site administrator) and my passkeys. */
@Component({
  selector: 'ns-home-page',
  imports: [RouterLink, TranslocoDirective, TopBar, FamilyList, PasskeyList],
  template: `
    <ns-top-bar />
    <main class="page" *transloco="let t">
      <section class="intro">
        <h1>{{ t('home.welcome', { name: session.me()?.displayName }) }}</h1>
        @if (session.isSiteAdmin()) {
          <p class="lead">{{ t('home.siteAdminLead') }}</p>
          <a class="ns-button" routerLink="/admin/family-admins">{{ t('home.admin') }}</a>
        } @else {
          <p class="lead">{{ t('home.lead') }}</p>
        }
      </section>
      @if (!session.isSiteAdmin()) {
        <ns-family-list />
      }
      <ns-passkey-list />
    </main>
  `,
  styles: `
    .page { max-width: 1040px; margin: 0 auto; padding: clamp(24px, 4vw, 48px) max(5vw, 16px);
      display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1fr); gap: 32px; align-items: start; }
    .intro { display: flex; flex-direction: column; gap: 14px; align-items: flex-start; }
    h1 { font-size: clamp(30px, 3.4vw, 40px); font-weight: 800; }
    .lead { margin: 0; color: var(--ns-muted); }
    @media (max-width: 760px) { .page { grid-template-columns: minmax(0, 1fr); } }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomePage {
  /** The session, read by the template. */
  protected readonly session = inject(SessionService);
}
