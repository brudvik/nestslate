import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { SmartHomeApi } from '../../core/smart-home/smart-home-api';
import { HomeyCallbackPage } from './homey-callback.page';

/**
 * Builds the page for a callback address.
 * @param query What Athom sent back.
 * @param api The API stand-in.
 * @returns The fixture and the router spy.
 */
async function make(query: Record<string, string>, api: Partial<SmartHomeApi>) {
  const navigate = vi.fn().mockResolvedValue(true);
  TestBed.configureTestingModule({
    imports: [HomeyCallbackPage, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
    providers: [
      { provide: SmartHomeApi, useValue: api },
      { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(query) } } },
      { provide: Router, useValue: { navigate } },
    ],
  });
  const fixture = TestBed.createComponent(HomeyCallbackPage);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return { fixture, navigate };
}

/** Hands Athom's code to the server and goes on to the family, or says why not. */
describe('HomeyCallbackPage', () => {
  it('finishes and goes to the family', async () => {
    const api = { finishHomeyLogin: vi.fn().mockResolvedValue('f1') };
    const { navigate } = await make({ code: 'c', state: 's' }, api);
    expect(api.finishHomeyLogin).toHaveBeenCalledWith('c', 's');
    expect(navigate).toHaveBeenCalledWith(['/families', 'f1', 'smarthome'], { replaceUrl: true });
  });

  it('says the sign-in was cancelled when Athom sent no code', async () => {
    const api = { finishHomeyLogin: vi.fn() };
    const { fixture } = await make({ error: 'access_denied' }, api);
    expect(api.finishHomeyLogin).not.toHaveBeenCalled();
    expect((fixture.nativeElement as HTMLElement).querySelector('[role=alert]')).not.toBeNull();
  });
});
