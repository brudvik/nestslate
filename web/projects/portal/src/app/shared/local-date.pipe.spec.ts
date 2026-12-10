import { TestBed } from '@angular/core/testing';
import { TranslocoService, TranslocoTestingModule } from '@jsverse/transloco';
import { LocalDatePipe } from './local-date.pipe';

/** Dates follow the portal's language, and change with it. */
describe('LocalDatePipe', () => {
  it('writes Norwegian dates in Norwegian and English ones in English', () => {
    TestBed.configureTestingModule({
      imports: [TranslocoTestingModule.forRoot({ langs: { nb: {}, en: {} }, translocoConfig: { defaultLang: 'nb', availableLangs: ['nb', 'en'] } })],
    });
    const pipe = TestBed.runInInjectionContext(() => new LocalDatePipe());
    const date = new Date(2026, 11, 10, 16, 36);

    expect(pipe.transform(date, 'short')).toBe('10.12.2026, 16:36');
    expect(pipe.transform(date, 'shortTime')).toBe('16:36');
    TestBed.inject(TranslocoService).setActiveLang('en');
    expect(pipe.transform(date, 'short')).toBe('10/12/2026, 16:36');
    expect(pipe.transform(null)).toBe('');
  });
});
