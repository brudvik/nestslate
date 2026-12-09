import { ChangeDetectionStrategy, Component } from '@angular/core';

/**
 * The locked screen: what an unpaired display shows. NestSlate Connect (QR code, pairing code and live revocation)
 * replaces this placeholder in the next slice.
 */
@Component({
  selector: 'nsd-locked-screen',
  template: `
    <main class="locked">
      <img src="brand/nestslate-logo-stacked-dark.svg" alt="NestSlate" />
      <p>NestSlate Display</p>
    </main>
  `,
  styles: `
    .locked { height: 100%; display: grid; place-content: center; justify-items: center; gap: 24px;
      background: radial-gradient(circle at 80% 10%, color-mix(in srgb, var(--ns-indigo) 40%, transparent), transparent 60%), var(--ns-night);
      color: var(--ns-night-muted); font: 600 2vw var(--ns-font); }
    img { width: min(40vw, 420px); height: auto; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LockedScreen {}
