import { DestroyRef, Injectable, inject, signal } from '@angular/core';

/** One timer's state, kept per widget. */
export interface TimerState {
  /** When it rings (epoch ms), while running. */
  endsAt: number | null;
  /** Milliseconds left, while paused. */
  pausedLeft: number | null;
  /** When it started ringing (epoch ms), until dismissed. */
  ringingSince: number | null;
}

/** Where the timers are remembered, so a reload or a board turning away does not lose them. */
export const TIMERS_STORAGE_KEY = 'nestslate.kitchenTimers';

/** How long a finished timer keeps ringing unless someone taps it. */
export const RING_MS = 60_000;

/** The longest a timer runs. */
export const MAX_TIMER_MS = 12 * 60 * 60_000;

const IDLE: TimerState = { endsAt: null, pausedLeft: null, ringingSince: null };

/**
 * The kitchen timers on this screen, by widget id. Only this screen knows them: nothing goes to the server. They live
 * here rather than in the widget, so a timer keeps counting (and rings) while a rotation shows another board, and
 * survives a reload. The alarm is a beep made with Web Audio, started from the tap that starts the timer, since
 * browsers allow sound only after a touch.
 */
@Injectable({ providedIn: 'root' })
export class KitchenTimers {
  /** The current time, ticking each quarter second while anything runs or rings. */
  readonly now = signal(Date.now());

  private readonly states = signal<Record<string, TimerState>>(KitchenTimers.load());
  private audio: AudioContext | null = null;
  private lastBeep = 0;

  constructor() {
    const timer = setInterval(() => this.tick(), 250);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  /**
   * A timer's state.
   * @param id The widget.
   * @returns The state.
   */
  state(id: string): TimerState {
    return this.states()[id] ?? IDLE;
  }

  /**
   * Milliseconds left, or `null` when idle or ringing.
   * @param id The widget.
   * @returns The time left.
   */
  left(id: string): number | null {
    const s = this.state(id);
    if (s.pausedLeft !== null) return s.pausedLeft;
    return s.endsAt === null ? null : Math.max(0, s.endsAt - this.now());
  }

  /**
   * Starts a timer, or adds to one that runs.
   * @param id The widget.
   * @param ms How long, or how much more.
   */
  start(id: string, ms: number): void {
    this.unlockAudio();
    const now = Date.now();
    const s = this.state(id);
    const base = s.pausedLeft ?? (s.endsAt !== null ? s.endsAt - now : 0);
    this.set(id, { endsAt: now + Math.min(MAX_TIMER_MS, Math.max(0, base) + ms), pausedLeft: null, ringingSince: null });
  }

  /**
   * Pauses a running timer, or lets a paused one run on.
   * @param id The widget.
   */
  toggle(id: string): void {
    this.unlockAudio();
    const s = this.state(id);
    if (s.endsAt !== null) this.set(id, { ...IDLE, pausedLeft: Math.max(0, s.endsAt - Date.now()) });
    else if (s.pausedLeft !== null) this.set(id, { ...IDLE, endsAt: Date.now() + s.pausedLeft });
  }

  /**
   * Stops a timer, or silences one that rings.
   * @param id The widget.
   */
  stop(id: string): void {
    this.set(id, IDLE);
  }

  private tick(): void {
    const now = Date.now();
    this.now.set(now);
    let ringing = false;
    for (const [id, s] of Object.entries(this.states())) {
      if (s.endsAt !== null && s.endsAt <= now) this.set(id, { ...IDLE, ringingSince: now });
      else if (s.ringingSince !== null && now - s.ringingSince > RING_MS) this.set(id, IDLE);
      else if (s.ringingSince !== null) ringing = true;
    }
    if (ringing && now - this.lastBeep >= 1000) {
      this.lastBeep = now;
      this.beep();
    }
  }

  private set(id: string, state: TimerState): void {
    this.states.update((all) => {
      const next = { ...all };
      if (state.endsAt === null && state.pausedLeft === null && state.ringingSince === null) delete next[id];
      else next[id] = state;
      return next;
    });
    try {
      localStorage.setItem(TIMERS_STORAGE_KEY, JSON.stringify(this.states()));
    } catch {
      // Private mode or full storage: the timers still run until the page reloads.
    }
  }

  private unlockAudio(): void {
    try {
      this.audio ??= new AudioContext();
      void this.audio.resume();
    } catch {
      this.audio = null;
    }
  }

  /** Three short beeps. */
  private beep(): void {
    const ctx = this.audio;
    if (!ctx) return;
    for (let i = 0; i < 3; i++) {
      const at = ctx.currentTime + i * 0.22;
      const osc = ctx.createOscillator();
      const gain = ctx.createGain();
      osc.frequency.value = 880;
      gain.gain.setValueAtTime(0.0001, at);
      gain.gain.exponentialRampToValueAtTime(0.4, at + 0.02);
      gain.gain.exponentialRampToValueAtTime(0.0001, at + 0.16);
      osc.connect(gain).connect(ctx.destination);
      osc.start(at);
      osc.stop(at + 0.18);
    }
  }

  private static load(): Record<string, TimerState> {
    try {
      const raw = JSON.parse(localStorage.getItem(TIMERS_STORAGE_KEY) ?? '{}') as unknown;
      return raw && typeof raw === 'object' ? (raw as Record<string, TimerState>) : {};
    } catch {
      return {};
    }
  }
}
