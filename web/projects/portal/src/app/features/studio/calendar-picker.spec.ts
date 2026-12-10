import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { CalendarPicker } from './calendar-picker';

/** Calendars are combined in the order ticked, at most five, and unticking lets the next ones move up. */
describe('CalendarPicker', () => {
  function render(chosen: string[]) {
    TestBed.configureTestingModule({ imports: [CalendarPicker, TranslocoTestingModule.forRoot({ langs: { nb: {} } })] });
    const fixture = TestBed.createComponent(CalendarPicker);
    const calendars = ['a', 'b', 'c', 'd', 'e', 'f'].map((id) => ({ id, kind: 'Calendar', name: id.toUpperCase(), host: 'x', fetchedAtUtc: null, error: null }));
    fixture.componentRef.setInput('calendars', calendars);
    fixture.componentRef.setInput('chosen', chosen);
    const changed = vi.fn();
    fixture.componentInstance.changed.subscribe(changed);
    fixture.detectChanges();
    const boxes = [...(fixture.nativeElement as HTMLElement).querySelectorAll('input')] as HTMLInputElement[];
    return { boxes, changed };
  }

  it('adds a calendar after the ones chosen and removes one in place', () => {
    const { boxes, changed } = render(['c', 'a']);
    boxes[1].dispatchEvent(new Event('change'));
    expect(changed).toHaveBeenLastCalledWith(['c', 'a', 'b']);
    boxes[2].dispatchEvent(new Event('change'));
    expect(changed).toHaveBeenLastCalledWith(['a']);
  });

  it('stops at five', () => {
    const { boxes } = render(['a', 'b', 'c', 'd', 'e']);
    expect(boxes[5].disabled).toBe(true);
    expect(boxes[0].disabled).toBe(false);
  });
});
