import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { PhotoUrls } from 'widgets';

/** A family photo as the portal lists it. */
export interface FamilyPhotoView {
  /** The photo. */
  id: string;
  /** Who added it, or `null` when they have left the family. */
  uploadedBy: string | null;
  /** When, UTC. */
  uploadedAtUtc: string;
  /** Width in pixels. */
  width: number;
  /** Height in pixels. */
  height: number;
  /** Whether the signed-in member may remove it. */
  canDelete: boolean;
}

/** The most photos a family keeps, as the API allows. */
export const MAX_PHOTOS = 200;

/**
 * Typed calls for the family's photos. Also gives the photo widget its pictures in Studio and previews: the photo's own
 * address, which the browser fetches with the signed-in member's cookie. The family comes from the page's address.
 */
@Injectable({ providedIn: 'root' })
export class PhotosApi implements PhotoUrls {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  /**
   * The family's photos, newest first.
   * @param familyId The family.
   * @returns The photos.
   */
  list(familyId: string): Promise<FamilyPhotoView[]> {
    return firstValueFrom(this.http.get<FamilyPhotoView[]>(`/api/families/${familyId}/photos`));
  }

  /**
   * Adds a photo, already scaled down to a JPEG.
   * @param familyId The family.
   * @param jpeg The picture.
   * @returns A promise that settles when it is stored.
   */
  upload(familyId: string, jpeg: Blob): Promise<unknown> {
    return firstValueFrom(this.http.post(`/api/families/${familyId}/photos`, jpeg, { headers: { 'Content-Type': 'image/jpeg' } }));
  }

  /**
   * Removes a photo.
   * @param familyId The family.
   * @param id The photo.
   * @returns A promise that settles when it is gone.
   */
  remove(familyId: string, id: string): Promise<unknown> {
    return firstValueFrom(this.http.delete(`/api/families/${familyId}/photos/${id}`));
  }

  /**
   * A photo's address.
   * @param familyId The family.
   * @param id The photo.
   * @returns The URL.
   */
  src(familyId: string, id: string): string {
    return `/api/families/${familyId}/photos/${id}`;
  }

  /**
   * The photo widget's pictures, for the family whose page is open.
   * @param id The photo.
   * @returns Its address, or `null` outside a family's pages.
   */
  url(id: string): Promise<string | null> {
    const family = /\/families\/([0-9a-f-]{36})(\/|$)/i.exec(this.router.url)?.[1];
    return Promise.resolve(family ? this.src(family, id) : null);
  }
}
