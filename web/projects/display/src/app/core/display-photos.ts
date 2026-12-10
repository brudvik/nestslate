import { Injectable, inject } from '@angular/core';
import { PhotoUrls } from 'widgets';
import { DeviceStore } from './device-store';

/** How many fetched pictures are kept as local URLs; more are released, oldest first. */
const KEEP = 4;

/**
 * Gives the photo widget its pictures on a display: an `<img>` cannot send the device token, so each picture is
 * fetched with it and shown through a `blob:` URL. A few are kept so a short rotation does not fetch again; the
 * browser's cache (the API marks photos immutable) covers the rest.
 */
@Injectable({ providedIn: 'root' })
export class DisplayPhotos implements PhotoUrls {
  private readonly device = inject(DeviceStore);
  private readonly cache = new Map<string, Promise<string | null>>();

  /**
   * A local URL for a photo.
   * @param id The photo.
   * @returns The URL, or `null` when the server refuses or cannot be reached.
   */
  url(id: string): Promise<string | null> {
    const known = this.cache.get(id);
    if (known) return known;
    const loading = this.fetch(id);
    this.cache.set(id, loading);
    void loading.then((u) => { if (!u) this.cache.delete(id); });
    while (this.cache.size > KEEP) {
      const [oldest, url] = this.cache.entries().next().value!;
      this.cache.delete(oldest);
      void url.then((u) => u && URL.revokeObjectURL(u));
    }
    return loading;
  }

  private async fetch(id: string): Promise<string | null> {
    const token = this.device.load()?.token;
    if (!token) return null;
    try {
      const response = await fetch(`/api/display/photos/${encodeURIComponent(id)}`, { headers: { Authorization: `Bearer ${token}` } });
      return response.ok ? URL.createObjectURL(await response.blob()) : null;
    } catch {
      return null;
    }
  }
}
