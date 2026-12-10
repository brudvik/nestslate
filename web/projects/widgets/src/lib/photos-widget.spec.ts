import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { PHOTO_URLS, PhotosWidget } from './photos-widget';

/** The photo on screen follows the clock, and its address comes from the hosting app. */
describe('PhotosWidget', () => {
  afterEach(() => vi.useRealTimers());

  it('shows the photo whose turn it is', async () => {
    vi.useFakeTimers({ toFake: ['Date', 'setInterval', 'clearInterval'] });
    vi.setSystemTime(new Date(65_000));
    const url = vi.fn((id: string) => Promise.resolve(`/p/${id}`));
    TestBed.configureTestingModule({
      imports: [PhotosWidget, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [{ provide: PHOTO_URLS, useValue: { url } }],
    });
    const fixture = TestBed.createComponent(PhotosWidget);
    fixture.componentRef.setInput('data', { photos: ['a', 'b', 'c'].map((id) => ({ id, width: 4, height: 3 })) });
    fixture.componentRef.setInput('seconds', 30);
    fixture.detectChanges();
    await Promise.resolve();
    await fixture.whenStable();
    fixture.detectChanges();
    // 65 s into the clock with 30 s per photo: the third turn, photo «c».
    expect((fixture.nativeElement as HTMLElement).querySelector('img')!.getAttribute('src')).toBe('/p/c');
    expect(url).toHaveBeenCalledWith('c');
  });

  it('says so when there are no photos', () => {
    TestBed.configureTestingModule({ imports: [PhotosWidget, TranslocoTestingModule.forRoot({ langs: { nb: { widgets: { noPhotos: 'Ingen bilder' } } } , preloadLangs: true, translocoConfig: { defaultLang: 'nb', availableLangs: ['nb'] } })] });
    const fixture = TestBed.createComponent(PhotosWidget);
    fixture.componentRef.setInput('data', { photos: [] });
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Ingen bilder');
  });
});
