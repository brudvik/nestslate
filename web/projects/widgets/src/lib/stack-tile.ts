import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { BoardWidget } from './board-layout';
import { WidgetContent } from './widget-content';
import { WidgetData } from './widget-data';
import { ROTATE_MS, showing } from './widget-stack';
import { WidgetTile } from './widget-tile';

/**
 * One place on a screen: a single widget, or a stack of them that shows whichever has something to show now (the
 * shopping list once something is on it, otherwise the clock). When several have, they take turns, fading from one to
 * the next, with dots telling how many there are. Rules in {@link showing}.
 */
@Component({
  selector: 'nsw-stack-tile',
  imports: [TranslocoDirective, WidgetContent, WidgetTile],
  template: `
    <ng-container *transloco="let t">
      @for (w of current(); track w.id) {
        <nsw-widget-tile class="card" [kind]="w.kind" [heading]="w.kind === 'clock' ? '' : t('widgets.' + w.kind)" [compact]="w.height === 1">
          <nsw-widget-content [widget]="w" [data]="data()[w.id]" [timeZone]="timeZone()" [locale]="locale()" />
        </nsw-widget-tile>
      }
      @if (cards().length > 1) {
        <span class="dots" aria-hidden="true">
          @for (w of cards(); track w.id; let i = $index) { <i [class.on]="i === index()"></i> }
        </span>
      }
    </ng-container>
  `,
  styles: `
    :host { position: relative; display: block; min-width: 0; min-height: 0; }
    .card { height: 100%; animation: show 0.8s ease-out; }
    .dots { position: absolute; right: 0.9em; bottom: 0.55em; display: flex; gap: 0.35em; }
    .dots i { width: 0.4em; height: 0.4em; border-radius: 50%; background: color-mix(in srgb, var(--ns-dark-text) 25%, transparent);
      transition: background 0.4s; }
    .dots i.on { background: color-mix(in srgb, var(--ns-dark-text) 70%, transparent); }
    @keyframes show { from { opacity: 0; } to { opacity: 1; } }
    @media (prefers-reduced-motion: reduce) { .card { animation: none; } }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StackTile {
  /** The widgets on this place, in priority order. */
  readonly stack = input.required<readonly BoardWidget[]>();

  /** The board's data, by widget id. */
  readonly data = input<Readonly<Record<string, WidgetData>>>({});

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  private readonly tick = signal(0);

  /** The cards taking turns now. */
  protected readonly cards = computed(() => {
    this.tick();
    return showing(this.stack(), this.data(), new Date(), this.timeZone());
  });

  /** Which of them shows. */
  protected readonly index = computed(() => this.tick() % this.cards().length);

  /** The card shown, as a list of one so a new card fades in. */
  protected readonly current = computed(() => [this.cards()[this.index()]]);

  constructor() {
    const timer = setInterval(() => this.tick.update((n) => n + 1), ROTATE_MS);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }
}
