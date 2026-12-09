import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';

/**
 * The brand's night panel beside setup and sign-in: the stacked logo for dark backgrounds, the tagline and the four
 * widget tiles from the house mark (weather, calendar, waste collection, lists) as a quiet motif.
 */
@Component({
  selector: 'ns-brand-panel',
  imports: [TranslocoDirective],
  templateUrl: './brand-panel.html',
  styleUrl: './brand-panel.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BrandPanel {}
