import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { SmartHomeApi } from '../../core/smart-home/smart-home-api';
import { HomeyAccountForm } from './homey-account-form';

/** Offers this portal's callback address and sends what was entered to the server, never into an address. */
describe('HomeyAccountForm', () => {
  it('shows the callback and reports a refusal', async () => {
    const api = { startHomeyLogin: vi.fn().mockRejectedValue(new Error('x')) };
    TestBed.configureTestingModule({
      imports: [HomeyAccountForm, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [{ provide: SmartHomeApi, useValue: api }],
    });
    const fixture = TestBed.createComponent(HomeyAccountForm);
    fixture.componentRef.setInput('familyId', 'f');
    fixture.componentRef.setInput('baseUrl', 'http://192.168.86.118');
    fixture.detectChanges();
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector<HTMLInputElement>('#homey-callback')!.value).toBe(`${location.origin}/smarthome/homey/callback`);
    for (const [id, value] of [['#homey-client-id', 'cid'], ['#homey-client-secret', 'sec']]) {
      const input = el.querySelector<HTMLInputElement>(id)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    }
    fixture.detectChanges();
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    fixture.detectChanges();
    expect(api.startHomeyLogin).toHaveBeenCalledWith('f', {
      baseUrl: 'http://192.168.86.118', clientId: 'cid', clientSecret: 'sec', redirectUri: `${location.origin}/smarthome/homey/callback`,
    });
    expect(el.querySelector('[role=alert]')).not.toBeNull();
  });
});
