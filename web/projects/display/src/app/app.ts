import { ChangeDetectionStrategy, Component, OnInit, effect, inject } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import { AppUpdates } from './core/app-updates';
import { DisplayStateService } from './core/display-state.service';
import { WakeLock } from './core/wake-lock';
import { useLanguage } from './core/display-i18n';
import { BoardScreen } from './board/board.screen';
import { LockedScreen } from './locked/locked.screen';
import { PairedScreen } from './paired/paired.screen';
import { NightClock } from './paired/night-clock.screen';
import { NightWatch } from './core/night';

/**
 * NestSlate Display's root: the locked screen until a family member connects the display, then its board (or a
 * clock with a hint while no board is chosen). At night it dims the board or shows only a dim clock, as set in the
 * portal.
 * Once paired the family's language is used and the screen is kept on; new versions are picked up by themselves.
 */
@Component({
  selector: 'nsd-root',
  imports: [BoardScreen, LockedScreen, PairedScreen, NightClock],
  template: `
    @if (state.phase() === 'paired' && night.mode() === 'Clock') {
      <nsd-night-clock />
    } @else if (state.phase() === 'paired' && state.board()) {
      <nsd-board-screen [class.dim]="night.mode() === 'Dim'" />
    } @else if (state.phase() === 'paired') {
      <nsd-paired-screen />
    } @else {
      <nsd-locked-screen />
    }
  `,
  styles: `
    :host { display: block; height: 100%; }
    /* Night, dimmed: the board stays but gives off far less light. */
    .dim { display: block; height: 100%; filter: brightness(0.38); transition: filter 2s; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App implements OnInit {
  /** The display's state. */
  protected readonly state = inject(DisplayStateService);

  /** What the display does right now at night. */
  protected readonly night = inject(NightWatch);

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
