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
        { provide: SourcesApi, useValue: { list, add, delete: vi.fn(), status: vi.fn(async () => ({ wasteEnabled: false })) } },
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

  it('adds a Min Renovasjon address and shows it by name', async () => {
    const addWasteAddress = vi.fn(async () => ({ id: 's3' }));
    const list = vi.fn(async () => [{ id: 's1', kind: 'Waste', name: 'Hjemme', host: 'komteksky.norkart.no', fetchedAtUtc: null, error: null }]);
    TestBed.configureTestingModule({
      imports: [FamilySources, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [
        { provide: SourcesApi, useValue: { list, add: vi.fn(), addWasteAddress, delete: vi.fn(), status: vi.fn(async () => ({ wasteEnabled: true })) } },
        { provide: FamilyContext, useValue: { id: () => 'f', name: () => 'Familien', isAdmin: () => true } },
      ],
    });
    const fixture = TestBed.createComponent(FamilySources);
    fixture.detectChanges();
    await fixture.whenStable();
    await fixture.whenStable();
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Min Renovasjon');
    expect(el.textContent).not.toContain('komteksky');
    expect(el.querySelector('option[value="MinRenovasjon"]')).not.toBeNull();

    const address = { text: 'Storgata 12', postalPlace: '3181 HORTEN', municipality: '3803', streetName: 'Storgata', streetCode: 1234, houseNumber: 12 };
    const c = fixture.componentInstance as unknown as {
      kind: { set(v: string): void }; name: { set(v: string): void }; address: { set(v: unknown): void; (): unknown }; add(): Promise<void>;
    };
    c.kind.set('MinRenovasjon');
    c.name.set('Tømming');
    c.address.set(address);
    await c.add();
    expect(addWasteAddress).toHaveBeenCalledWith('f', 'Tømming', address);
    expect(c.address()).toBeNull();
  });
});
