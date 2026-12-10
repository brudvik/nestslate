import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { MessagesWidget } from './messages-widget';

const langs = { nb: { widgets: { noMessages: 'Ingen beskjeder nå.' } } };

/** Tests the widgets that show what the family writes in the portal. */
describe('family widgets', () => {
  beforeEach(() => TestBed.configureTestingModule({ imports: [TranslocoTestingModule.forRoot({ langs, preloadLangs: true, translocoConfig: { defaultLang: 'nb', availableLangs: ['nb'] } })] }));

  it('shows the newest messages that fit, with who and when', () => {
    const fixture = TestBed.createComponent(MessagesWidget);
    const now = new Date().toISOString();
    const messages = [
      { text: 'Middag klokka fem', author: 'Kari', postedAtUtc: now },
      { text: 'Husk gymtøy', author: null, postedAtUtc: '2026-01-02T08:00:00Z' },
      { text: 'Eldst', author: 'Ola', postedAtUtc: '2026-01-01T08:00:00Z' },
    ];
    fixture.componentRef.setInput('data', { messages });
    fixture.componentRef.setInput('height', 1);
    fixture.componentRef.setInput('timeZone', 'Europe/Oslo');
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelectorAll('li').length).toBe(1);
    expect(el.querySelector('.meta')!.textContent!.trim()).toMatch(/^Kari · \d\d:\d\d$/);

    fixture.componentRef.setInput('height', 2);
    fixture.detectChanges();
    expect([...el.querySelectorAll('.text')].map((t) => t.textContent)).toEqual(['Middag klokka fem', 'Husk gymtøy', 'Eldst']);
    expect(el.querySelectorAll('.meta')[1].textContent!.trim()).toBe('2. jan.');

    fixture.componentRef.setInput('data', { messages: [] });
    fixture.detectChanges();
    expect(el.textContent).toContain('Ingen beskjeder nå.');
  });
});
