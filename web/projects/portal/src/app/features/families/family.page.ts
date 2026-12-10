import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { FamilyContext } from './family-context';

/**
 * One family (`/families/:id`): loads it and hosts its views (boards, screens, sources, members), which the side menu
 * opens. The views read the family from the {@link FamilyContext} provided here.
 */
@Component({
  selector: 'ns-family-page',
  imports: [RouterOutlet, TranslocoDirective],
  providers: [FamilyContext],
  template: `
    @if (error(); as key) {
      <p class="ns-error problem" role="alert" *transloco="let t">{{ t(key) }}</p>
    } @else if (context.family()) {
      <router-outlet />
    }
  `,
  styles: `
    :host { display: flex; flex-direction: column; flex: 1; min-height: 0; }
    .problem { margin: 24px; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyPage {
  /** The family, shared with the views. */
  protected readonly context = inject(FamilyContext);

  /** The family id from the route. */
  readonly id = input.required<string>();

  /** Translation key of a failed load, or `null`. */
  protected readonly error = signal<string | null>(null);

  constructor() {
    effect(() => {
      const id = this.id();
      this.error.set(null);
      this.context.open(id).catch((e) => this.error.set(errorKey(e)));
    });
  }
}
