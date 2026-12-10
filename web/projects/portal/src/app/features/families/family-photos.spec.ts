import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { PhotosApi } from '../../core/family/photos-api';
import { FamilyContext } from './family-context';
import { FamilyPhotos } from './family-photos';

/** Lists the family's photos and offers removal only where the member may remove. */
describe('FamilyPhotos', () => {
  it('lists photos and removes one', async () => {
    const photos = [
      { id: 'a', uploadedBy: 'Kari', uploadedAtUtc: '', width: 4, height: 3, canDelete: true },
      { id: 'b', uploadedBy: null, uploadedAtUtc: '', width: 4, height: 3, canDelete: false },
    ];
    const api = { list: vi.fn().mockResolvedValue(photos), remove: vi.fn().mockResolvedValue(null), src: (f: string, id: string) => `/x/${f}/${id}` };
    TestBed.configureTestingModule({
      imports: [FamilyPhotos, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [{ provide: PhotosApi, useValue: api }, { provide: FamilyContext, useValue: { id: () => 'f', name: () => 'Berg' } }],
    });
    const fixture = TestBed.createComponent(FamilyPhotos);
    fixture.detectChanges();
    await fixture.whenStable();
    await fixture.whenStable();
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect([...el.querySelectorAll('img')].map((i) => i.getAttribute('src'))).toEqual(['/x/f/a', '/x/f/b']);
    const buttons = el.querySelectorAll<HTMLButtonElement>('li button');
    expect(buttons).toHaveLength(1);
    buttons[0].click();
    await fixture.whenStable();
    expect(api.remove).toHaveBeenCalledWith('f', 'a');
  });
});
