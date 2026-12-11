import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { HooksApi } from '../../core/family/hooks-api';
import { MessageHooks } from './message-hooks';

/** Making a webhook shows its address once; removing one hides it again. */
describe('MessageHooks', () => {
  it('shows the new address once and lists the webhooks', async () => {
    const hooks = [{ id: 'h1', name: 'Homey', createdAtUtc: '', lastUsedAtUtc: null }];
    const api = { list: vi.fn().mockResolvedValueOnce([]).mockResolvedValue(hooks), create: vi.fn().mockResolvedValue({ id: 'h1', token: 'T' }), remove: vi.fn() };
    TestBed.configureTestingModule({
      imports: [MessageHooks, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [{ provide: HooksApi, useValue: api }],
    });
    const fixture = TestBed.createComponent(MessageHooks);
    fixture.componentRef.setInput('familyId', 'f');
    fixture.detectChanges();
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    const name = el.querySelector<HTMLInputElement>('#hook-name')!;
    name.value = 'Homey';
    name.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    el.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(api.create).toHaveBeenCalledWith('f', 'Homey');
    expect(el.querySelector<HTMLInputElement>('#hook-url')!.value).toBe(`${location.origin}/api/hooks/messages/T`);
    expect(el.querySelectorAll('li')).toHaveLength(1);
  });
});
