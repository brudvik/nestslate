import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { MessagesWidget } from './messages-widget';
import { upcomingOccasions } from './family-data';
import { TasksWidget } from './tasks-widget';

const langs = { nb: { widgets: { noMessages: 'Ingen beskjeder nå.', messagePassed: 'Utløpt', anyone: 'Alle', allDone: 'Ferdig' } } };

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

  it('puts passed messages last, dimmed, and drops them a day later', () => {
    const fixture = TestBed.createComponent(MessagesWidget);
    const ago = (hours: number) => new Date(Date.now() - hours * 3_600_000).toISOString();
    fixture.componentRef.setInput('data', { messages: [
      { text: 'Bading', author: 'Kari', postedAtUtc: ago(1), expiresAtUtc: ago(0.5) },
      { text: 'Middag', author: 'Ola', postedAtUtc: ago(2), expiresAtUtc: null },
      { text: 'Gammel', author: 'Ola', postedAtUtc: ago(30), expiresAtUtc: ago(26) },
    ] });
    fixture.componentRef.setInput('height', 3);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect([...el.querySelectorAll('li')].map((li) => [li.querySelector('.text')!.textContent, li.classList.contains('passed')]))
      .toEqual([['Middag', false], ['Bading', true]]);
    expect(el.querySelector('li.passed .tag')!.textContent).toBe('Utløpt');
  });

  it('finds the next birthdays and countdowns, with ages', () => {
    const occasions = [
      { name: 'Emma', kind: 'birthday' as const, month: 12, day: 13, year: 2016 },
      { name: 'Ola', kind: 'birthday' as const, month: 1, day: 5, year: null },
      { name: 'Skuddår', kind: 'birthday' as const, month: 2, day: 29, year: 2020 },
      { name: 'Jul', kind: 'countdown' as const, month: 12, day: 24, year: 2026 },
      { name: 'Ferie', kind: 'countdown' as const, month: 7, day: 1, year: 2026 },
    ];
    const next = upcomingOccasions(occasions, '2026-12-10');
    expect(next.map((o) => [o.name, o.date, o.days, o.age])).toEqual([
      ['Emma', '2026-12-13', 3, 10],
      ['Jul', '2026-12-24', 14, null],
      ['Ola', '2027-01-05', 26, null],
      ['Skuddår', '2027-02-28', 80, 7],
    ]);
    expect(upcomingOccasions(occasions, '2026-12-13')[0].days).toBe(0);
  });

  it('shows each member’s progress and next task', () => {
    const fixture = TestBed.createComponent(TasksWidget);
    fixture.componentRef.setInput('data', { name: 'Uke', people: [
      { name: 'Emma', done: 3, total: 5, next: 'Støvsuge', stars: 4 },
      { name: 'Ola', done: 2, total: 2, next: null, stars: 0 },
      { name: null, done: 0, total: 1, next: 'Handle' },
    ] });
    fixture.detectChanges();
    const rows = [...(fixture.nativeElement as HTMLElement).querySelectorAll('li')].map((li) => [...li.children].map((c) => c.textContent!.replace(/\s+/g, ' ').trim()).filter(Boolean).join(' '));
    expect(rows).toEqual(['Emma 3/5 › Støvsuge ★ 4', 'Ola 2/2 Ferdig', 'Alle 0/1 › Handle']);

    fixture.componentRef.setInput('showStars', false);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('★');
  });
});
