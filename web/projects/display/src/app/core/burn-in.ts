import { DestroyRef, Injectable, inject, signal } from '@angular/core';

/** How often the board moves, in milliseconds. */
export const SHIFT_MS = 15 * 60_000;

/** The positions the board moves between, in pixels: a slow loop that never strays more than 4 px. */
export const SHIFTS: readonly (readonly [number, number])[] = [[0, 0], [3, 1], [1, 4], [-2, 3], [-4, -1], [-1, -3], [2, -4], [4, -2]];

/**
 * Protects screens that run day and night from burn-in: the whole board moves a few pixels every quarter of an
 * hour, too little to notice, enough that no edge sits on the same pixels for days.
 */
@Injectable({ providedIn: 'root' })
export class BurnIn {
  private step = 0;

  /** The current offset as a CSS transform. */
  readonly transform = signal('translate(0px, 0px)');

  constructor() {
    const timer = setInterval(() => this.next(), SHIFT_MS);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  /** Moves to the next position. */
  next(): void {
    this.step = (this.step + 1) % SHIFTS.length;
    const [x, y] = SHIFTS[this.step];
    this.transform.set(`translate(${x}px, ${y}px)`);
  }
}
