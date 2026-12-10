import { BoardWidget } from './board-layout';
import { WidgetData, todayIn } from './widget-data';
import { hasContent, showing, stackableKinds, stacksOf } from './widget-stack';

/** A widget on the cells 0,0 4×3. */
function card(id: string, kind: BoardWidget['kind'], settings: Record<string, unknown> = {}): BoardWidget {
  return { id, kind, x: 0, y: 0, width: 4, height: 3, settings };
}

/** Data with status ok. */
function ok(data: unknown): WidgetData {
  return { status: 'ok', data } as WidgetData;
}

/** A date some days from now, `yyyy-MM-dd`, in the browser's zone. */
function day(offset: number): string {
  return todayIn(null, new Date(Date.now() + offset * 86_400_000));
}

/** Stacks show what has something to show, take turns, and fall back to what always has. */
describe('widget stacks', () => {
  const shopping = card('s', 'shopping');
  const tasks = card('t', 'tasks');
  const clock = card('c', 'clock');
  const weather = card('w', 'weather');

  it('groups widgets on the same cells, in board order', () => {
    const elsewhere = { ...clock, id: 'x', x: 4 };
    expect(stacksOf([shopping, elsewhere, clock]).map((s) => s.map((w) => w.id))).toEqual([['s', 'c'], ['x']]);
  });

  it('shows a list once something is on it, and the clock otherwise', () => {
    const empty = { s: ok({ name: 'H', remaining: 0, total: 2, items: [] }) };
    const full = { s: ok({ name: 'H', remaining: 2, total: 2, items: ['Melk', 'Brød'] }) };
    expect(showing([shopping, clock], empty, new Date(), null).map((w) => w.id)).toEqual(['c']);
    expect(showing([shopping, clock], full, new Date(), null).map((w) => w.id)).toEqual(['s']);
  });

  it('lets cards with something take turns, and cards that always have something too', () => {
    const data = {
      s: ok({ name: 'H', remaining: 1, total: 1, items: ['Melk'] }),
      t: ok({ name: 'O', people: [{ name: 'Emma', done: 1, total: 2, next: 'Rydde' }] }),
    };
    expect(showing([shopping, tasks, clock], data, new Date(), null).map((w) => w.id)).toEqual(['s', 't']);
    expect(showing([weather, clock], {}, new Date(), null).map((w) => w.id)).toEqual(['w', 'c']);
    expect(showing([shopping, tasks], {}, new Date(), null).map((w) => w.id)).toEqual(['t']);
  });

  it('follows the day limits set for occasions and waste', () => {
    const waste = ok({ pickups: [{ title: 'Papir', date: day(2) }] });
    expect(hasContent(card('r', 'waste'), waste, new Date(), null)).toBe(false);
    expect(hasContent(card('r', 'waste', { withinDays: 3 }), waste, new Date(), null)).toBe(true);
    const [, m, d] = day(10).split('-').map(Number);
    const occasions = ok({ occasions: [{ name: 'Emma', kind: 'birthday', month: m, day: d, year: null }] });
    expect(hasContent(card('o', 'occasions'), occasions, new Date(), null)).toBe(false);
    expect(hasContent(card('o', 'occasions', { withinDays: 14 }), occasions, new Date(), null)).toBe(true);
  });

  it('offers only kinds that fit, while there is room', () => {
    expect(stackableKinds(['clock', 'calendar', 'transit'], { x: 0, y: 0, width: 2, height: 1 }, 1)).toEqual(['clock']);
    expect(stackableKinds(['clock'], { x: 0, y: 0, width: 4, height: 3 }, 4)).toEqual([]);
  });
});
