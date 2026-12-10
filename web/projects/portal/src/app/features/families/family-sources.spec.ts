import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { SourcesApi } from '../../core/sources/sources-api';
import { FamilyContext } from './family-context';
import { FamilySources } from './family-sources';

/** The sources view lists hosts, never links, and clears the link after adding. */
describe('FamilySources', () => {
  it('adds a source and forgets the link', async () => {
    const add = vi.fn(async () => ({ id: 's2' }));
    const list = vi.fn(async () => [{ id: 's1', kind: 'Waste', name: 'Tømming', host: 'kommune.no', fetchedAtUtc: null, error: 'source.denied' }]);
    TestBed.configureTestingModule({
      imports: [FamilySources, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [
        { provide: SourcesApi, useValue: { list, add, delete: vi.fn() } },
        { provide: FamilyContext, useValue: { id: () => 'f', name: () => 'Familien', isAdmin: () => true } },
      ],
    });
    const fixture = TestBed.createComponent(FamilySources);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('kommune.no');
    expect(el.querySelector('.problem')!.textContent).toContain('widgets.status.source_denied');

    const component = fixture.componentInstance as unknown as { name: { set(v: string): void }; url: { set(v: string): void; (): string }; add(): Promise<void> };
    component.name.set('Familie');
    component.url.set('webcal://cal.example.no/x.ics');
    await component.add();
    expect(add).toHaveBeenCalledWith('f', 'Calendar', 'Familie', 'webcal://cal.example.no/x.ics');
    expect(component.url()).toBe('');
  });
});
