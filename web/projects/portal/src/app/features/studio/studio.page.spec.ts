import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { DashboardsApi } from '../../core/dashboards/dashboards-api';
import { SourcesApi } from '../../core/sources/sources-api';
import { ListsApi } from '../../core/family/lists-api';
import { SessionService } from '../../core/auth/session.service';
import { StudioPage } from './studio.page';

/** Studio adds widgets at the first free place and saves the whole layout. */
describe('StudioPage', () => {
  it('adds a widget and saves', async () => {
    const save = vi.fn(async () => undefined);
    TestBed.configureTestingModule({
      imports: [StudioPage, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [
        provideRouter([]),
        { provide: SessionService, useValue: { me: () => null, signedIn: () => false, isSiteAdmin: () => false, signOut: vi.fn() } },
        { provide: ListsApi, useValue: { list: vi.fn(async () => []) } },
        { provide: SourcesApi, useValue: { list: vi.fn(async () => []), status: vi.fn(async () => ({ weatherEnabled: true, transitEnabled: true })) } },
        {
          provide: DashboardsApi,
          useValue: { get: vi.fn(async () => ({ id: 'd', name: 'Kjøkken', widgets: [], updatedAtUtc: '', canEdit: true })), save },
        },
      ],
    });
    const fixture = TestBed.createComponent(StudioPage);
    fixture.componentRef.setInput('familyId', 'f');
    fixture.componentRef.setInput('dashboardId', 'd');
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve)); // let the board load finish
    fixture.detectChanges();

    (fixture.nativeElement.querySelector('ns-studio-palette .tile') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('.widget').length).toBe(1);

    const saveButton = [...fixture.nativeElement.querySelectorAll('button')].find((b: HTMLButtonElement) => b.textContent?.includes('studio.save')) as HTMLButtonElement;
    saveButton.click();
    await fixture.whenStable();
    expect(save).toHaveBeenCalledWith('f', 'd', 'Kjøkken', [expect.objectContaining({ kind: 'clock', x: 0, y: 0, width: 2, height: 2 })], []);
  });
});
