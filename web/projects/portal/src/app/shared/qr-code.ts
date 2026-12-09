import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import QRCode from 'qrcode';

/** One dark module of the QR code, in module units. */
interface Module {
  /** Column. */
  x: number;
  /** Row. */
  y: number;
}

/**
 * Draws a QR code as SVG. The modules use `currentColor` on a white tile with a quiet zone, so the colours come
 * from the brand palette and the code stays readable on dark backgrounds too.
 */
@Component({
  selector: 'ns-qr-code',
  template: `
    <svg [attr.viewBox]="viewBox()" role="img" [attr.aria-label]="label()" shape-rendering="crispEdges">
      <rect [attr.width]="size() + 8" [attr.height]="size() + 8" class="tile" />
      @for (m of modules(); track $index) {
        <rect [attr.x]="m.x + 4" [attr.y]="m.y + 4" width="1" height="1" />
      }
    </svg>
  `,
  styles: `
    :host { display: inline-block; width: 220px; max-width: 100%; color: var(--ns-navy); }
    svg { display: block; width: 100%; height: auto; border-radius: 12px; fill: currentColor; }
    .tile { fill: var(--ns-white); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QrCode {
  /** The text to encode, for example an invitation link. */
  readonly value = input.required<string>();

  /** Accessible description, already translated. */
  readonly label = input('');

  /** The QR matrix (medium error correction: survives a smudged screen). */
  private readonly matrix = computed(() => QRCode.create(this.value(), { errorCorrectionLevel: 'M' }).modules);

  /** Modules per side. */
  protected readonly size = computed(() => this.matrix().size);

  /** The viewBox, with a four-module quiet zone. */
  protected readonly viewBox = computed(() => `0 0 ${this.size() + 8} ${this.size() + 8}`);

  /** The dark modules. */
  protected readonly modules = computed<Module[]>(() => {
    const { size, data } = this.matrix();
    const dark: Module[] = [];
    for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) if (data[y * size + x]) dark.push({ x, y });
    return dark;
  });
}
