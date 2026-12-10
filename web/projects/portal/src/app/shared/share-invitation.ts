import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { CreatedInvitation } from '../core/families/families-api';
import { QrCode } from 'widgets';
import { LocalDatePipe } from './local-date.pipe';

/**
 * Shows a new invitation so it can be shared: QR code to scan, the link to copy or send with the phone's share sheet,
 * and when it expires. The link is only available now; afterwards only a revoke button remains.
 */
@Component({
  selector: 'ns-share-invitation',
  imports: [LocalDatePipe, TranslocoDirective, QrCode],
  template: `
    <section class="share" *transloco="let t">
      <ns-qr-code [value]="invitation().link" [label]="t('invite.qrLabel')" />
      <div class="details">
        <label for="invite-link">{{ t('invite.link') }}</label>
        <input id="invite-link" readonly [value]="invitation().link" (focus)="$any($event.target).select()" />
        <div class="buttons">
          <button class="ns-button" type="button" (click)="copy()">{{ copied() ? t('invite.copied') : t('invite.copy') }}</button>
          @if (canShare) {
            <button class="ns-button secondary" type="button" (click)="share(t('invite.shareTitle'))">{{ t('invite.share') }}</button>
          }
        </div>
        <p class="hint">{{ t('invite.expires', { date: (invitation().expiresAtUtc | localDate: 'medium') }) }}</p>
        @if (invitation().emailed) {
          <p class="hint">{{ t('invite.emailed') }}</p>
        }
        <p class="hint">{{ t('invite.once') }}</p>
      </div>
    </section>
  `,
  styles: `
    .share { display: flex; gap: 20px; flex-wrap: wrap; align-items: flex-start; padding: 18px; border-radius: var(--ns-radius);
      background: var(--ns-primary-soft); }
    .details { flex: 1 1 240px; display: flex; flex-direction: column; gap: 10px; }
    .buttons { display: flex; gap: 8px; flex-wrap: wrap; }
    .hint { margin: 0; font-size: 14px; color: var(--ns-muted); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShareInvitation {
  /** The invitation just created. */
  readonly invitation = input.required<CreatedInvitation>();

  /** Whether the link was just copied. */
  protected readonly copied = signal(false);

  /** Whether the browser has a share sheet (phones). */
  protected readonly canShare = typeof navigator !== 'undefined' && typeof navigator.share === 'function';

  /** Copies the link. */
  protected async copy(): Promise<void> {
    await navigator.clipboard.writeText(this.invitation().link);
    this.copied.set(true);
    setTimeout(() => this.copied.set(false), 2500);
  }

  /**
   * Opens the phone's share sheet with the link.
   * @param title The share title, already translated.
   */
  protected async share(title: string): Promise<void> {
    try {
      await navigator.share({ title, url: this.invitation().link });
    } catch {
      // Cancelled by the person; nothing to do.
    }
  }
}
