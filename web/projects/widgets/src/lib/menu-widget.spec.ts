import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { MenuWidget, menuDays } from './menu-widget';

/** The weekly menu: today first, every day in order, a dash for a day without dinner. */
describe('MenuWidget', () => {
  it('lists today and the days after, with or without dinner', () => {
    const days = menuDays([{ date: '2026-12-11', text: 'Taco' }, { date: '2026-12-13', text: 'Pizza' }, { date: '2026-12-10', text: 'Gammel' }], '2026-12-11', 3);
    expect(days).toEqual([
      { date: '2026-12-11', today: true, text: 'Taco' },
      { date: '2026-12-12', today: false, text: null },
      { date: '2026-12-13', today: false, text: 'Pizza' },
    ]);
  });

  it('shows more days in taller tiles, at most a week', () => {
    TestBed.configureTestingModule({ imports: [MenuWidget, TranslocoTestingModule.forRoot({ langs: { nb: {} } })] });
    const fixture = TestBed.createComponent(MenuWidget);
    fixture.componentRef.setInput('data', { meals: [] });
    fixture.componentRef.setInput('height', 2);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelectorAll('li')).toHaveLength(3);
    expect(el.querySelector('li.today .dish')!.textContent).toBe('–');
    fixture.componentRef.setInput('height', 6);
    fixture.detectChanges();
    expect(el.querySelectorAll('li')).toHaveLength(7);
  });
});
