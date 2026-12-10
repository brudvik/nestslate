import { ChangeDetectionStrategy, Component, DestroyRef, InjectionToken, computed, effect, inject, input, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

/** A family photo in the photo widget's data. */
export interface PhotoRef {
  /** The photo's id. */
  id: string;
  /** Width in pixels. */
  width: number;
  /** Height in pixels. */
  height: number;
}

/** The photo widget's data: the family's photos, oldest first. */
export interface PhotosData {
  /** The photos. */
  photos: PhotoRef[];
}

/**
 * Turns a photo id into an address an `<img>` can show. The portal answers with the photo's own URL (its cookie goes
 * along); the display fetches the picture with its token and answers with a local `blob:` URL.
 */
export interface PhotoUrls {
  /**
   * The address of a photo.
   * @param id The photo.
   * @returns A URL, or `null` when the picture cannot be had.
   */
  url(id: string): Promise<string | null>;
}

/** Provided by the app that hosts the widgets; without it the widget shows no pictures. */
export const PHOTO_URLS = new InjectionToken<PhotoUrls>('PHOTO_URLS');

/** The times offered for each photo, in seconds. */
export const PHOTO_SECONDS = [10, 30, 60, 300, 900] as const;

/**
 * The photo widget: the family's photos one at a time, each for a chosen time. The photo on screen follows the clock
 * (like rotation between boards), so screens side by side show the same photo. Pictures fill the tile, cut at the edges;
 * one picture is fetched at a time.
 */
@Component({
  selector: 'nsw-photos-widget',
  imports: [TranslocoPipe],
  template: `
    @if (!data().photos.length) {
      <p class="empty">{{ 'widgets.noPhotos' | transloco }}</p>
    } @else if (url(); as src) {
      <img [src]="src" alt="" [class.fit]="fit() === 'contain'" />
    }
  `,
  styles: `
    :host { display: block; height: 100%; position: relative; overflow: hidden; border-radius: inherit; }
    img { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; animation: fade 0.8s ease; }
    img.fit { object-fit: contain; }
    .empty { margin: 0; opacity: 0.7; }
    @keyframes fade { from { opacity: 0; } to { opacity: 1; } }
    @media (prefers-reduced-motion: reduce) { img { animation: none; } }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PhotosWidget {
  /** The photos. */
  readonly data = input.required<PhotosData>();

  /** How long each photo stays, in seconds. */
  readonly seconds = input(30);

  /** `cover` fills the tile, `contain` shows the whole picture. */
  readonly fit = input<'cover' | 'contain'>('cover');

  private readonly urls = inject(PHOTO_URLS, { optional: true });
  private readonly now = signal(Date.now());

  /** The photo whose turn it is. */
  protected readonly current = computed(() => {
    const photos = this.data().photos;
    if (!photos.length) return null;
    const period = Math.max(5, this.seconds()) * 1000;
    return photos[Math.floor(this.now() / period) % photos.length];
  });

  /** The address of the current photo, once fetched. */
  protected readonly url = signal<string | null>(null);

  constructor() {
    const timer = setInterval(() => this.now.set(Date.now()), 1000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
    effect(() => {
      const photo = this.current();
      if (!photo || !this.urls) return;
      // Keep the old picture until the next one is ready, so the tile never flashes empty.
      void this.urls.url(photo.id).then((u) => {
        if (this.current()?.id === photo.id && u) this.url.set(u);
      });
    });
  }
}
