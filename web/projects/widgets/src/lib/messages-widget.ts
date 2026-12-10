import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { MessagesData } from './family-data';
import { localDate, localeTag, todayIn } from './widget-data';

/**
 * The messages widget: notes the family posts in the portal («Dinner at 5»), the newest first and largest, with who
 * wrote it and when. A one-row tile shows only the newest; taller tiles show more.
 */
@Component({
  selector: 'nsw-messages-widget',
  imports: [TranslocoPipe],
  template: `
    @let list = shown();
    @if (list.length === 0) {
      <p class="empty">{{ 'widgets.noMessages' | transloco }}</p>
    } @else {
      <ul>
        @for (m of list; track $index) {
          <li>
            <span class="text">{{ m.text }}</span>
            <span class="meta">
              @if (m.author) { {{ m.author }} · }{{ m.when }}
            </span>
          </li>
        }
      </ul>
    }
  `,
  styles: `
    :host { display: block; height: 100%; overflow: hidden; container-type: size; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; gap: 0.6em; }
    li { display: grid; gap: 0.1em; padding-left: 0.6em; border-left: 3px solid color-mix(in srgb, var(--ns-orange) 70%, transparent); }
    li:first-child .text { font-size: 1.3em; font-weight: 700; }
    .text { line-height: 1.2; overflow-wrap: anywhere; }
    .meta { font-size: 0.8em; color: color-mix(in srgb, var(--ns-dark-text) 65%, transparent); }
    .empty { margin: 0; opacity: 0.7; }
    :host(.compact) ul { height: 100%; align-content: center; }
    :host(.compact) li:first-child .text { font-size: min(7cqw, 30cqh); display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical;
      overflow: hidden; }
    :host(.compact) .meta { font-size: min(4.5cqw, 18cqh); }
  `,
  host: { '[class.compact]': 'height() === 1' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MessagesWidget {
  /** The messages. */
  readonly data = input.required<MessagesData>();

  /** Tile height in rows: more messages fit in taller tiles. */
  readonly height = input(2);

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  /** The messages that fit, each with when it was posted: the time today, otherwise the date. */
  protected readonly shown = computed(() => {
    const zone = this.timeZone() ?? undefined;
    const today = todayIn(zone);
    const time = new Intl.DateTimeFormat(localeTag(this.locale()), { hour: '2-digit', minute: '2-digit', timeZone: zone });
    const date = new Intl.DateTimeFormat(localeTag(this.locale()), { day: 'numeric', month: 'short', timeZone: zone });
    return this.data().messages.slice(0, this.height() === 1 ? 1 : this.height() * 2 - 1).map((m) => ({
      ...m,
      when: (localDate(m.postedAtUtc, zone) === today ? time : date).format(new Date(m.postedAtUtc)),
    }));
  });
}
