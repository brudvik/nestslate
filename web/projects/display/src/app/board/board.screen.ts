import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { BoardGrid } from 'widgets';
import { BurnIn } from '../core/burn-in';
import { DisplayStateService } from '../core/display-state.service';

/**
 * The family board, full screen, moved a few pixels now and then against burn-in. A small note shows while the server
 * cannot be reached.
 */
@Component({
  selector: 'nsd-board-screen',
  imports: [TranslocoDirective, BoardGrid],
  template: `
    <main class="board" *transloco="let t">
      <nsw-board-grid [style.transform]="burnIn.transform()" [widgets]="state.board()?.widgets ?? []" [data]="state.board()?.data ?? {}" [timeZone]="state.device()?.timeZone" [locale]="state.device()?.locale" />
      @if (state.stale()) {
        <p class="stale" role="status">{{ t('paired.offline') }}</p>
      }
    </main>
  `,
  styles: `
    .board { position: relative; height: 100%; padding: 1.6vmin; box-sizing: border-box;
      background: radial-gradient(70% 90% at 0% 100%, color-mix(in srgb, var(--ns-indigo) 16%, transparent), transparent 70%),
        radial-gradient(60% 70% at 100% 0%, color-mix(in srgb, var(--ns-slate-purple) 12%, transparent), transparent 70%), var(--ns-night);
      color: var(--ns-night-ink); font-family: var(--ns-font); font-size: clamp(14px, 2.2vmin, 30px); }
    .stale { position: absolute; right: 2vmin; bottom: 1vmin; margin: 0; font-size: 0.7em; color: var(--ns-dark-accent); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardScreen {
  /** The display's state, read by the template. */
  protected readonly state = inject(DisplayStateService);

  /** The burn-in offset, read by the template. */
  protected readonly burnIn = inject(BurnIn);
}
