import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/** The portal's root component: hosts the routed pages. */
@Component({
  selector: 'ns-root',
  imports: [RouterOutlet],
  template: '<router-outlet />',
  styles: ':host { display: block; min-height: 100%; }',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {}
