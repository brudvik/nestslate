import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionService } from '../core/auth/session.service';
import { LanguagePicker } from './language-picker';

/** The portal's top bar: logo (light or dark by system theme), language and sign-out. */
@Component({
  selector: 'ns-top-bar',
  imports: [RouterLink, TranslocoDirective, LanguagePicker],
  template: `
    <header class="bar" *transloco="let t">
      <a routerLink="/" class="home" [attr.aria-label]="t('app.name')">
        <picture>
          <source media="(prefers-color-scheme: dark)" srcset="brand/nestslate-logo-horizontal-dark.svg" />
          <img src="brand/nestslate-logo-horizontal-light.svg" [alt]="t('app.name')" />
        </picture>
      </a>
      <div class="actions">
        <ns-language-picker />
        <button class="ns-button secondary" type="button" (click)="signOut()">{{ t('home.signOut') }}</button>
      </div>
    </header>
  `,
  styles: `
    .bar { display: flex; align-items: center; justify-content: space-between; gap: 16px; flex-wrap: wrap;
      padding: 14px max(5vw, 16px); border-bottom: 1px solid var(--ns-line); }
    img { display: block; height: 40px; width: auto; }
    .actions { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TopBar {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);

  /** Signs out and returns to the sign-in page. */
  protected async signOut(): Promise<void> {
    await this.session.signOut();
    await this.router.navigateByUrl('/sign-in');
  }
}
