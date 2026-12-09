import { ChangeDetectionStrategy, Component, OnInit, effect, inject } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import { AppUpdates } from './core/app-updates';
import { DisplayStateService } from './core/display-state.service';
import { WakeLock } from './core/wake-lock';
import { useLanguage } from './core/display-i18n';
import { BoardScreen } from './board/board.screen';
import { LockedScreen } from './locked/locked.screen';
import { PairedScreen } from './paired/paired.screen';

/**
 * NestSlate Display's root: the locked screen until a family member connects the display, then its board (or a
 * clock with a hint while no board is chosen).
 * Once paired the family's language is used and the screen is kept on; new versions are picked up by themselves.
 */
@Component({
  selector: 'nsd-root',
  imports: [BoardScreen, LockedScreen, PairedScreen],
  template: `
    @if (state.phase() === 'paired' && state.board()) {
      <nsd-board-screen />
    } @else if (state.phase() === 'paired') {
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
    const wakeLock = inject(WakeLock);
    effect(() => {
      const locale = this.state.device()?.locale;
      if (locale) useLanguage(transloco, locale);
    });
    effect(() => void wakeLock.keepOn(this.state.phase() === 'paired'));
    inject(AppUpdates).start();
  }

  /** Starts NestSlate Connect. */
  ngOnInit(): Promise<void> {
    return this.state.start();
  }
}
