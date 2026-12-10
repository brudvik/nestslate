import { BoardWidget } from 'widgets';
import { StudioLayouts } from './studio-layouts';

/** A clock widget. */
function clock(id: string): BoardWidget {
  return { id, kind: 'clock', x: 0, y: 0, width: 2, height: 1, settings: { showSeconds: true } };
}

/** Studio keeps every layout while one is edited on the canvas. */
describe('StudioLayouts', () => {
  it('copies the canvas into a new layout with new ids, and keeps edits when switching', () => {
    const layouts = new StudioLayouts();
    layouts.load([]);
    const own = [clock('a')];
    const evening = layouts.add({ name: 'Kveld', startMinute: 1020, endMinute: 1320 }, own);
    expect(evening[0].id).not.toBe('a');
    expect(evening[0].settings).toEqual({ showSeconds: true });

    const edited = [...evening, clock('b')];
    expect(layouts.switchTo(null, edited)).toEqual(own);
    const saved = layouts.all(own);
    expect(saved.widgets).toEqual(own);
    expect(saved.layouts[0].widgets.map((w) => w.id)).toContain('b');
  });

  it('renames and removes the layout being edited', () => {
    const layouts = new StudioLayouts();
    layouts.load([]);
    layouts.add({ name: 'Kveld', startMinute: 1020, endMinute: 1320 }, [clock('a')]);
    layouts.edit({ name: 'Middag', startMinute: 960, endMinute: 1140 });
    expect(layouts.currentLayout()?.name).toBe('Middag');
    layouts.remove();
    expect(layouts.layouts()).toEqual([]);
    expect(layouts.current()).toBeNull();
  });
});
