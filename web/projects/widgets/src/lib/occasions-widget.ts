import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { OccasionsData, upcomingOccasions } from './family-data';
import { localeTag, todayIn } from './widget-data';

/**
 * The occasions widget: the family's next birthdays and countdowns, the soonest first and largest («Emma turns 10 ·
 * 3 days left»). The count always says what it counts, so anyone passing the screen understands it. A birthday today
 * is celebrated: the row glows, the cake bobs and confetti falls (still, for those who ask for reduced motion).
 * Worked out on the screen from today's date in the family's time zone, so it turns over at midnight by itself.
 */
@Component({
  selector: 'nsw-occasions-widget',
  imports: [TranslocoPipe],
  template: `
    @let list = shown();
    @if (list.length === 0) {
      <p class="empty">{{ 'widgets.noOccasions' | transloco }}</p>
    } @else {
      <ul>
        @for (o of list; track $index) {
          <li [class.today]="o.days === 0" [class.party]="o.days === 0 && o.kind === 'birthday'">
            @if (o.days === 0 && o.kind === 'birthday') {
              <span class="confetti" aria-hidden="true">@for (c of confetti; track $index) { <i [style.left.%]="c.x" [style.animation-delay.s]="c.delay" [style.background]="c.color"></i> }</span>
            }
            <span class="icon" aria-hidden="true">{{ o.kind === 'birthday' ? '🎂' : '⏳' }}</span>
            <span class="what">
              <span class="name">{{ o.title }}</span>
              <span class="when">{{ o.when }}</span>
            </span>
            @if (o.days > 0) {
              <span class="days"><strong>{{ o.days }}</strong><small>{{ (o.days === 1 ? 'widgets.dayLeft' : 'widgets.daysLeft') | transloco }}</small></span>
            }
          </li>
        }
      </ul>
    }
  `,
  styles: `
    :host { display: block; height: 100%; overflow: hidden; container-type: size; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; gap: 0.5em; }
    li { position: relative; display: grid; grid-template-columns: auto 1fr auto; align-items: center; gap: 0.6em; }
    li:first-child .name { font-size: 1.25em; font-weight: 700; }
    .icon { font-size: 1.3em; }
    .what { display: grid; min-width: 0; line-height: 1.2; }
    .name { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .when { font-size: 0.8em; color: color-mix(in srgb, var(--ns-dark-text) 65%, transparent); }
    .when::first-letter { text-transform: uppercase; }
    .days { display: grid; justify-items: end; line-height: 1; color: var(--ns-dark-accent); }
    .days strong { font-size: 1.3em; font-weight: 800; font-variant-numeric: tabular-nums; }
    .days small { font-size: 0.65em; color: color-mix(in srgb, var(--ns-dark-text) 65%, transparent); white-space: nowrap; }
    /*
     * The glow is its own layer just around the row, fully transparent at all four edges (two crossing fades), so it
     * melts into the card and is never cut off by the tile.
     */
    li.party { isolation: isolate; }
    li.party::before { content: ''; position: absolute; inset: -0.4em -0.6em; z-index: -1; pointer-events: none;
      background: linear-gradient(100deg, transparent 5%, color-mix(in srgb, var(--ns-dark-accent) 30%, transparent) 50%, transparent 95%) 0 0 / 250% 100%;
      -webkit-mask-image: linear-gradient(90deg, transparent, var(--ns-white) 30%, var(--ns-white) 70%, transparent),
        linear-gradient(180deg, transparent, var(--ns-white) 35%, var(--ns-white) 65%, transparent);
      -webkit-mask-composite: source-in;
      mask-image: linear-gradient(90deg, transparent, var(--ns-white) 30%, var(--ns-white) 70%, transparent),
        linear-gradient(180deg, transparent, var(--ns-white) 35%, var(--ns-white) 65%, transparent);
      mask-composite: intersect;
      animation: glow 5s ease-in-out infinite; }
    li.party .icon { display: inline-block; animation: bob 1.6s ease-in-out infinite; }
    /* Confetti glides in: it fades in over the first part of its fall and out at the end, inside a softly masked band. */
    .confetti { position: absolute; inset: -0.4em 0; pointer-events: none;
      -webkit-mask-image: linear-gradient(180deg, transparent, var(--ns-white) 45%, var(--ns-white) 70%, transparent);
      mask-image: linear-gradient(180deg, transparent, var(--ns-white) 45%, var(--ns-white) 70%, transparent); }
    .confetti i { position: absolute; top: 0; width: 0.35em; height: 0.55em; border-radius: 1px; opacity: 0; animation: fall 3.2s linear infinite; }
    @keyframes glow { 0%, 100% { background-position: 100% 0; } 50% { background-position: 0 0; } }
    @keyframes bob { 0%, 100% { transform: translateY(0) rotate(0); } 25% { transform: translateY(-12%) rotate(-8deg); } 75% { transform: translateY(-6%) rotate(8deg); } }
    @keyframes fall { 0% { opacity: 0; transform: translateY(0) rotate(0); } 40% { opacity: 0.9; } 75% { opacity: 0.9; } 100% { opacity: 0; transform: translateY(320%) rotate(540deg); } }
    @media (prefers-reduced-motion: reduce) { li.party::before, li.party .icon, .confetti i { animation: none; } .confetti { display: none; } }
    li.today .when { color: var(--ns-dark-accent); font-weight: 700; }
    .empty { margin: 0; opacity: 0.7; }
    :host(.compact) ul { height: 100%; align-content: center; }
    :host(.compact) li:first-child .name { font-size: min(7cqw, 30cqh); }
    :host(.compact) .icon, :host(.compact) .days strong { font-size: min(8cqw, 34cqh); }
    :host(.compact) .days small { font-size: min(3.6cqw, 14cqh); }
    :host(.compact) .when { font-size: min(4.5cqw, 18cqh); }
  `,
  host: { '[class.compact]': 'height() === 1' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OccasionsWidget {
  /** The occasions. */
  readonly data = input.required<OccasionsData>();

  /** Tile height in rows: more occasions fit in taller tiles. */
  readonly height = input(2);

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  /** Confetti pieces for a birthday today: fixed places and delays, in the brand's colours. */
  protected readonly confetti = ['--ns-weather', '--ns-calendar', '--ns-waste', '--ns-coral', '--ns-dark-accent', '--ns-orange', '--ns-weather', '--ns-calendar']
    .map((token, i) => ({ x: 6 + i * 12, delay: (i * 0.41) % 3.2, color: `var(${token})` }));

  private readonly transloco = inject(TranslocoService);
  private readonly now = signal(new Date());

  /** The next occasions that fit, with a title («Emma turns 10») and when («in 3 days · Friday 12 Dec»). */
  protected readonly shown = computed(() => {
    const today = todayIn(this.timeZone(), this.now());
    const date = new Intl.DateTimeFormat(localeTag(this.locale()), { weekday: 'long', day: 'numeric', month: 'short', timeZone: 'UTC' });
    const t = (key: string, params?: Record<string, unknown>) => this.transloco.translate(key, params);
    return upcomingOccasions(this.data().occasions, today).slice(0, this.height() === 1 ? 1 : this.height() * 2 - 1).map((o) => ({
      ...o,
      title: o.age !== null ? t('widgets.turns', { name: o.name, age: o.age }) : o.name,
      when: o.days === 0 ? t('widgets.today') : o.days === 1 ? t('widgets.tomorrow') : date.format(new Date(`${o.date}T12:00:00Z`)),
    }));
  });

  constructor() {
    const timer = setInterval(() => this.now.set(new Date()), 60_000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }
}
