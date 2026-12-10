import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { SmartHomeApi } from '../../core/smart-home/smart-home-api';
import { FamilyContext } from './family-context';
import { FamilySmartHome } from './family-smart-home';

/**
 * Builds the page.
 * @param admin Whether the member is a family administrator.
 * @param api The API stand-in.
 * @returns The fixture.
 */
async function make(admin: boolean, api: Partial<SmartHomeApi>) {
  TestBed.configureTestingModule({
    imports: [FamilySmartHome, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
    providers: [{ provide: SmartHomeApi, useValue: api }, { provide: FamilyContext, useValue: { id: () => 'f', name: () => 'Berg', isAdmin: () => admin } }],
  });
  const fixture = TestBed.createComponent(FamilySmartHome);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return fixture;
}

/** Administrators connect a system and the key is not kept in the page; members only see what is connected. */
describe('FamilySmartHome', () => {
  it('connects Homey and keeps the key out of the form afterwards', async () => {
    const api = { list: vi.fn().mockResolvedValue([]), configure: vi.fn().mockResolvedValue(undefined), remove: vi.fn() };
    const fixture = await make(true, api);
    const el = fixture.nativeElement as HTMLElement;
    const url = el.querySelector<HTMLInputElement>('#Homey-url')!;
    const token = el.querySelector<HTMLInputElement>('#Homey-token')!;
    url.value = 'http://192.168.1.20';
    url.dispatchEvent(new Event('input'));
    token.value = 'secret';
    token.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    await fixture.whenStable();
    el.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    fixture.detectChanges();
    await fixture.whenStable();
    expect(api.configure).toHaveBeenCalledWith('f', 'Homey', 'http://192.168.1.20', 'secret');
    expect(el.querySelector<HTMLInputElement>('#Homey-token')!.value).toBe('');
  });

  it('shows members the connection without a form', async () => {
    const api = { list: vi.fn().mockResolvedValue([{ provider: 'HomeAssistant', baseUrl: 'http://ha.local:8123', updatedAtUtc: '2026-12-01T10:00:00Z' }]) };
    const el = (await make(false, api)).nativeElement as HTMLElement;
    expect(el.querySelectorAll('form')).toHaveLength(0);
    expect(el.querySelectorAll('.ok')).toHaveLength(1);
  });
});
