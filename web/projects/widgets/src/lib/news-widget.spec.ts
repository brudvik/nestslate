import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { NEWS_FOCUS_MS, NewsData, NewsWidget } from './news-widget';

const DATA: NewsData = {
  title: 'NRK',
  items: [
    { title: 'Første', link: 'https://nrk.no/1', publishedUtc: '2026-12-10T08:00:00Z', summary: 'Mer om første' },
    { title: 'Andre', link: null, publishedUtc: null, summary: 'Mer om andre' },
  ],
};

/**
 * Builds the widget at a given time.
 * @param now The clock.
 * @param width The tile's width.
 * @returns The element.
 */
function make(now: number, width = 4): HTMLElement {
  vi.useFakeTimers({ toFake: ['Date', 'setInterval', 'clearInterval'] });
  vi.setSystemTime(new Date(now));
  TestBed.configureTestingModule({ imports: [NewsWidget, TranslocoTestingModule.forRoot({ langs: { nb: {} } })] });
  const fixture = TestBed.createComponent(NewsWidget);
  fixture.componentRef.setInput('data', DATA);
  fixture.componentRef.setInput('width', width);
  fixture.componentRef.setInput('height', 2);
  fixture.componentRef.setInput('timeZone', 'Europe/Oslo');
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

/** Headlines take turns in focus; the one in focus shows its summary and, on a wide tile, a QR code for its link. */
describe('NewsWidget', () => {
  afterEach(() => vi.useRealTimers());

  it('focuses the first headline with its summary and QR code', () => {
    const el = make(0);
    expect(el.querySelector('li.focus .title')!.textContent).toBe('Første');
    expect(el.querySelector('.summary')!.textContent).toBe('Mer om første');
    expect(el.querySelector('ns-qr-code')).not.toBeNull();
  });

  it('moves on, and shows no QR code for a headline without a link', () => {
    const el = make(NEWS_FOCUS_MS);
    expect(el.querySelector('li.focus .title')!.textContent).toBe('Andre');
    expect(el.querySelector('ns-qr-code')).toBeNull();
  });

  it('has no QR code on a narrow tile', () => {
    expect(make(0, 3).querySelector('ns-qr-code')).toBeNull();
  });
});
