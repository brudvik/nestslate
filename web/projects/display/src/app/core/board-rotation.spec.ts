import { rotationAt } from './board-rotation';
import { BoardWidget } from 'widgets';
import { DisplayBoard } from './display-api';

const w = (id: string): BoardWidget => ({ id, kind: 'clock', x: 0, y: 0, width: 2, height: 2, settings: {} }) as BoardWidget;
const board: DisplayBoard = {
  id: 'main', name: 'Gang', updatedAtUtc: '', widgets: [w('a')], rotationSeconds: 30,
  rotation: [{ id: 'second', name: 'Strøm', widgets: [w('b')] }, { id: 'third', name: 'Buss', widgets: [w('c')] }],
};

/** Boards take turns by the clock, so screens stay in step; without a rotation nothing changes. */
describe('rotationAt', () => {
  it('turns every period, the same on every screen', () => {
    const at = (seconds: number) => rotationAt(board, new Date(Date.UTC(2026, 11, 10, 12, 0, seconds)), 'UTC');
    expect([at(0), at(30), at(59), at(90)].map((r) => r.widgets[0].id)).toEqual(['a', 'b', 'b', 'a']);
    expect(at(45).nextInMs).toBe(15_000);
    expect(at(0).count).toBe(3);
  });

  it('shows the main board alone without a rotation', () => {
    const r = rotationAt({ ...board, rotation: [] }, new Date(), 'UTC');
    expect([r.index, r.count, r.nextInMs, r.widgets[0].id]).toEqual([0, 1, null, 'a']);
  });
});
