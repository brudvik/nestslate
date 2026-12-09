import { TestBed } from '@angular/core/testing';
import { QrCode } from './qr-code';

/** The QR code draws modules in currentColor on a white tile with a quiet zone. */
describe('QrCode', () => {
  it('draws a scannable matrix for a link', async () => {
    await TestBed.configureTestingModule({ imports: [QrCode] }).compileComponents();
    const fixture = TestBed.createComponent(QrCode);
    fixture.componentRef.setInput('value', 'http://localhost:4200/invite/abc');
    fixture.componentRef.setInput('label', 'QR');
    fixture.detectChanges();

    const svg = fixture.nativeElement.querySelector('svg') as SVGElement;
    const [, , width] = svg.getAttribute('viewBox')!.split(' ').map(Number);
    expect(width).toBeGreaterThanOrEqual(21 + 8); // at least version 1 plus the quiet zone
    expect(svg.querySelectorAll('rect').length).toBeGreaterThan(100);
    expect(svg.getAttribute('aria-label')).toBe('QR');
  });
});
