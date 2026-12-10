import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { toUploadJpeg } from '../../core/family/photo-resize';
import { FamilyPhotoView, MAX_PHOTOS, PhotosApi } from '../../core/family/photos-api';
import { PageHeader } from '../../shared/page-header';
import { FamilyContext } from './family-context';

/**
 * The family's photos for the photo widget. Every member can add pictures; they are scaled down and re-encoded in the
 * browser first, which also leaves out where they were taken. Whoever added a photo and administrators can remove it.
 */
@Component({
  selector: 'ns-family-photos',
  imports: [TranslocoDirective, PageHeader],
  template: `
    <section class="ns-view" *transloco="let t">
      <ns-page-header [heading]="t('nav.photos')" [context]="context.name()">
        <label class="ns-button" [class.disabled]="busy() || photos().length >= max">
          <input type="file" accept="image/*" multiple [disabled]="busy() || photos().length >= max" (change)="add($event)" />
          {{ t('photos.add') }}
        </label>
      </ns-page-header>
      <div class="ns-view-body">
        <section class="ns-panel fill">
          <header class="ns-panel-head"><h2>{{ t('photos.title', { count: photos().length, max: max }) }}</h2></header>
          <div class="ns-panel-body body">
            <p class="ns-hint">{{ t('photos.hint') }}</p>
            @if (error(); as key) {
              <p class="ns-error" role="alert">{{ t(key) }}</p>
            }
            @if (busy() && progress()) {
              <p class="ns-hint" role="status">{{ t('photos.uploading', progress()!) }}</p>
            }
            @if (loaded() && !photos().length) {
              <p class="ns-empty">{{ t('photos.none') }}</p>
            }
            <ul class="grid">
              @for (p of photos(); track p.id) {
                <li>
                  <img [src]="api.src(context.id(), p.id)" alt="" loading="lazy" [attr.width]="p.width" [attr.height]="p.height" />
                  <span class="meta">{{ p.uploadedBy ?? t('messages.formerMember') }}</span>
                  @if (p.canDelete) {
                    <button class="ns-button ghost small" type="button" [disabled]="busy()" (click)="remove(p)">{{ t('photos.delete') }}</button>
                  }
                </li>
              }
            </ul>
          </div>
        </section>
      </div>
    </section>
  `,
  styles: `
    :host { display: contents; }
    .fill { height: 100%; }
    .body { overflow-y: auto; }
    input[type='file'] { position: absolute; width: 1px; height: 1px; opacity: 0; pointer-events: none; }
    label.disabled { opacity: 0.5; pointer-events: none; }
    .grid { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fill, minmax(180px, 1fr)); gap: 12px; }
    li { position: relative; display: flex; flex-direction: column; gap: 6px; }
    img { width: 100%; aspect-ratio: 4 / 3; height: auto; object-fit: cover; border-radius: 10px; background: var(--ns-line); }
    .meta { font-size: 13px; color: var(--ns-muted); }
    li .ns-button { position: absolute; top: 6px; right: 6px; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyPhotos implements OnInit {
  /** The API, read by the template for photo addresses. */
  protected readonly api = inject(PhotosApi);

  /** The family, read by the template. */
  protected readonly context = inject(FamilyContext);

  /** The most photos a family keeps. */
  protected readonly max = MAX_PHOTOS;

  /** The photos, newest first. */
  protected readonly photos = signal<FamilyPhotoView[]>([]);

  /** Whether the list has loaded once. */
  protected readonly loaded = signal(false);

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** How far an upload of several pictures has come. */
  protected readonly progress = signal<{ done: number; total: number } | null>(null);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads the photos. */
  async ngOnInit(): Promise<void> {
    await this.run(() => this.load());
  }

  /**
   * Scales down and uploads the chosen pictures, one at a time.
   * @param event The file input's change.
   */
  protected async add(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const files = [...(input.files ?? [])].slice(0, Math.max(0, this.max - this.photos().length));
    input.value = '';
    if (!files.length) return;
    await this.run(async () => {
      for (const [i, file] of files.entries()) {
        this.progress.set({ done: i, total: files.length });
        let jpeg: Blob;
        try {
          jpeg = await toUploadJpeg(file);
        } catch {
          throw new Error('photo.unreadable');
        }
        await this.api.upload(this.context.id(), jpeg);
      }
      await this.load();
    });
    this.progress.set(null);
  }

  /**
   * Removes a photo.
   * @param photo The photo.
   */
  protected remove(photo: FamilyPhotoView): Promise<void> {
    return this.run(async () => {
      await this.api.remove(this.context.id(), photo.id);
      await this.load();
    });
  }

  private async load(): Promise<void> {
    this.photos.set(await this.api.list(this.context.id()));
    this.loaded.set(true);
  }

  private async run(work: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await work();
    } catch (e) {
      this.error.set(e instanceof Error && e.message === 'photo.unreadable' ? 'errors.photo.unreadable' : errorKey(e));
      await this.load().catch(() => undefined);
    } finally {
      this.busy.set(false);
    }
  }
}
