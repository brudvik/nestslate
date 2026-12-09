import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { QrCode } from 'widgets';
import { DisplayStateService } from '../core/display-state.service';

/**
 * What an unconnected display shows: a large QR code to the portal, the code in plain text for typing, and three
 * short steps. Readable from across a room on a TV, and on a small tablet in portrait.
 */
@Component({
  selector: 'nsd-locked-screen',
  imports: [TranslocoDirective, QrCode],
  templateUrl: './locked.screen.html',
  styleUrl: './locked.screen.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LockedScreen {
  /** The display's state, read by the template. */
  protected readonly state = inject(DisplayStateService);

  /** Where to type the code by hand: the portal's connect page, without scheme. */
  protected readonly manualUrl = computed(() => {
    const link = this.state.pairing()?.link ?? '';
    return link.replace(/^https?:\/\//, '').replace(/\/[^/]*$/, '');
  });
}
