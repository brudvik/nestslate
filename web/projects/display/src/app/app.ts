import { ChangeDetectionStrategy, Component, OnInit, effect, inject } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import { DisplayStateService } from './core/display-state.service';
import { useLanguage } from './core/display-i18n';
import { LockedScreen } from './locked/locked.screen';
import { PairedScreen } from './paired/paired.screen';

/**
 * NestSlate Display's root: the locked screen until a family member connects the display, then the paired screen.
 * Once paired the family's language is used.
 */
@Component({
  selector: 'nsd-root',
  imports: [LockedScreen, PairedScreen],
  template: `
    @if (state.phase() === 'paired') {
      <nsd-paired-screen />
    } @else {
      <nsd-locked-screen />
    }
  `,
  styles: ':host { display: block; height: 100%; }',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App implements OnInit {
  /** The display's state. */
  protected readonly state = inject(DisplayStateService);

  constructor() {
    const transloco = inject(TranslocoService);
    effect(() => {
      const locale = this.state.device()?.locale;
      if (locale) useLanguage(transloco, locale);
    });
  }

  /** Starts NestSlate Connect. */
  ngOnInit(): Promise<void> {
    return this.state.start();
  }
}
