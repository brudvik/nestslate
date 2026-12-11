import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { QrCode } from './qr-code';

/** One headline, as the server stores it. */
export interface NewsItem {
  /** The headline, plain text. */
  title: string;
  /** The article, if the feed gives one. */
  link: string | null;
  /** When it was published, UTC. */
  publishedUtc: string | null;
  /** The first sentences, plain text. */
  summary: string | null;
}

/** A news widget's data: the feed's own title and its headlines, newest first. */
export interface NewsData {
  /** The feed's title. */
  title: string | null;
  /** The headlines. */
  items: NewsItem[];
}

/** How long each headline is the one in focus, in milliseconds. */
export const NEWS_FOCUS_MS = 20_000;

/**
 * The news widget: the latest headlines from a family's RSS or Atom feed (a newspaper, the school, the sports club).
 * One headline at a time is in focus and shows its first sentences; on a wide tile a QR code beside it opens the
 * article on a phone, since a screen on the wall cannot be clicked. Everything is plain text: the server strips markup.
 */
@Component({
  selector: 'nsw-news-widget',
  imports: [TranslocoPipe, QrCode],
  template: `
    @let items = shown();
    @if (!items.length) {
      <p class="empty">{{ 'widgets.noNews' | transloco }}</p>
    } @else {
      <div class="news" [class.with-qr]="qr()">
        <ul>
          @for (item of items; track $index) {
            <li [class.focus]="$index === focus()">
              <span class="title">{{ item.title }}</span>
              @if (item.publishedUtc) { <small class="when">{{ when(item.publishedUtc) }}</small> }
              @if ($index === focus() && item.summary && height() > 1) { <span class="summary">{{ item.summary }}</span> }
            </li>
          }
        </ul>
        @if (qr(); as link) {
          <ns-qr-code class="qr" [value]="link" [label]="'widgets.newsQr' | transloco" />
        }
      </div>
    }
  `,
  styles: `
    :host { display: block; height: 100%; overflow: hidden; }
    .news { display: grid; grid-template-columns: 1fr; gap: 0.8em; height: 100%; }
    .news.with-qr { grid-template-columns: 1fr auto; }
    ul { list-style: none; margin: 0; padding: 0; display: flex; flex-direction: column; gap: 0.45em; min-width: 0; overflow: hidden; }
    li { display: grid; grid-template-columns: 1fr auto; column-gap: 0.6em; padding-left: 0.6em; border-left: 3px solid transparent; }
    li.focus { border-left-color: var(--ns-indigo); }
    .title { min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-weight: 600; }
    li.focus .title { white-space: normal; font-weight: 800; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; }
    .when { white-space: nowrap; font-variant-numeric: tabular-nums; color: color-mix(in srgb, var(--ns-dark-text) 60%, transparent); }
    .summary { grid-column: 1 / -1; font-size: 0.85em; color: color-mix(in srgb, var(--ns-dark-text) 78%, transparent);
      display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; }
    .qr { width: 6.5em; align-self: center; }
    .empty { margin: 0; opacity: 0.7; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NewsWidget {
  /** The headlines. */
  readonly data = input.required<NewsData>();

  /** The tile's width in columns; four or more leaves room for a QR code. */
  readonly width = input(4);

  /** The tile's height in rows. */
  readonly height = input(2);

  /** Whether to show a QR code for the headline in focus (setting `qr`). */
  readonly showQr = input(true);

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  private readonly now = signal(Date.now());

  /** As many headlines as the tile has room for: about two per row. */
  protected readonly shown = computed(() => this.data().items.slice(0, Math.max(1, this.height() * 2 + (this.height() > 1 ? -1 : 0))));

  /** The headline in focus, taking turns. */
  protected readonly focus = computed(() => {
    const count = this.shown().length;
    return count ? Math.floor(this.now() / NEWS_FOCUS_MS) % count : 0;
  });

  /** The link to show as a QR code, when the tile is wide enough and the setting allows. */
  protected readonly qr = computed(() =>
    this.showQr() && this.width() >= 4 && this.height() >= 2 ? (this.shown()[this.focus()]?.link ?? null) : null);

  constructor() {
    const timer = setInterval(() => this.now.set(Date.now()), 1000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  /**
   * When a headline was published: the time today, otherwise the day and month.
   * @param utc When, UTC.
   * @returns The text.
   */
  protected when(utc: string): string {
    const date = new Date(utc);
    const zone = this.timeZone() ?? undefined;
    const locale = this.locale() === 'en' ? 'en-GB' : 'nb-NO';
    const day = (d: Date) => d.toLocaleDateString('sv-SE', { timeZone: zone });
    return day(date) === day(new Date(this.now()))
      ? date.toLocaleTimeString(locale, { timeZone: zone, hour: '2-digit', minute: '2-digit' })
      : date.toLocaleDateString(locale, { timeZone: zone, day: 'numeric', month: 'short' });
  }
}
