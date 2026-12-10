import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { SmartHomeApi } from '../../core/smart-home/smart-home-api';
import { PageHeader } from '../../shared/page-header';

/**
 * Where Athom sends a family administrator back after signing in for a Homey. Hands the code to the server, which
 * checks it against what was started in this browser, then goes to the family's smart-home page.
 */
@Component({
  selector: 'ns-homey-callback-page',
  imports: [TranslocoDirective, PageHeader, RouterLink],
  template: `
    <section class="ns-view" *transloco="let t">
      <ns-page-header [heading]="t('smartHome.Homey.name')" />
      <div class="ns-view-body">
        @if (error(); as key) {
          <p class="ns-error" role="alert">{{ t(key) }}</p>
          <a class="ns-button ghost" routerLink="/">{{ t('smartHome.account.back') }}</a>
        } @else {
          <p class="ns-hint">{{ t('smartHome.account.finishing') }}</p>
        }
      </div>
    </section>
  `,
  styles: `:host { display: contents; } .ns-button { align-self: flex-start; }`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomeyCallbackPage implements OnInit {
  private readonly api = inject(SmartHomeApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  /** Translation key of a failure, or `null` while finishing. */
  protected readonly error = signal<string | null>(null);

  /** Finishes the sign-in. */
  async ngOnInit(): Promise<void> {
    const query = this.route.snapshot.queryParamMap;
    const code = query.get('code');
    const state = query.get('state');
    if (!code || !state) {
      this.error.set('errors.smarthome.login_cancelled');
      return;
    }
    try {
      const familyId = await this.api.finishHomeyLogin(code, state);
      await this.router.navigate(['/families', familyId, 'smarthome'], { replaceUrl: true });
    } catch (e) {
      this.error.set(errorKey(e));
    }
  }
}
