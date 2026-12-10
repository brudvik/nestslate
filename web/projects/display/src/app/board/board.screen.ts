import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { BoardGrid } from 'widgets';
import { rotationAt } from '../core/board-rotation';
import { BurnIn } from '../core/burn-in';
import { DisplayStateService } from '../core/display-state.service';

/** At most this long between checks of the clock, so a layout starts within half a minute of its time, also offline. */
const TICK_MS = 30_000;

/**
 * The family board, full screen, moved a few pixels now and then against burn-in. A small note shows while the server
 * cannot be reached. A board can have other layouts for parts of the day (an evening board), and a display can take
 * turns between several boards; both follow the screen's own clock. Small dots show where in a rotation it is.
 */
@Component({
  selector: 'nsd-board-screen',
  imports: [TranslocoDirective, BoardGrid],
  template: `
    <main class="board" *transloco="let t">
      <nsw-board-grid [style.transform]="burnIn.transform()" [widgets]="page().widgets" [data]="state.board()?.data ?? {}" [timeZone]="state.device()?.timeZone" [locale]="state.device()?.locale" />
      @if (page().count > 1) {
        <ol class="dots" aria-hidden="true">
          @for (dot of dots(); track $index) { <li [class.on]="$index === page().index"></li> }
        </ol>
      }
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
    .dots { position: absolute; left: 50%; bottom: 0.5vmin; transform: translateX(-50%); display: flex; gap: 0.8vmin; margin: 0; padding: 0;
      list-style: none; }
    .dots li { width: 0.8vmin; height: 0.8vmin; border-radius: 50%; background: var(--ns-night-ink); opacity: 0.25; }
    .dots li.on { opacity: 0.7; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardScreen {
  /** The display's state, read by the template. */
  protected readonly state = inject(DisplayStateService);

  /** The burn-in offset, read by the template. */
  protected readonly burnIn = inject(BurnIn);

  private readonly now = signal(new Date());
  private timer: ReturnType<typeof setTimeout> | undefined;

  /** The board on screen now, and its widgets for the time of day. */
  protected readonly page = computed(() => rotationAt(this.state.board(), this.now(), this.state.device()?.timeZone));

  /** One dot per board in the rotation. */
  protected readonly dots = computed(() => Array.from({ length: this.page().count }));

  constructor() {
    this.tick();
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  /** Looks at the clock again at the next change of board, and at least every half minute for layouts. */
  private tick(): void {
    this.now.set(new Date());
    const next = this.page().nextInMs;
    this.timer = setTimeout(() => this.tick(), next === null ? TICK_MS : Math.min(TICK_MS, next + 50));
  }
}
