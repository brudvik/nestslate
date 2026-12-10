import { draggedKind, dropCells } from './widget-drag';

/** A widget dragged from the palette lands centred on the pointer, inside the board, and only palette drags count. */
describe('widget drag', () => {
  it('centres the widget on the pointer and keeps it inside the board', () => {
    expect(dropCells('clock', 5, 4)).toEqual({ x: 4, y: 3, width: 2, height: 2 });
    expect(dropCells('transit', 11.9, 7.9)).toEqual({ x: 9, y: 5, width: 3, height: 3 });
    expect(dropCells('weather', -3, -3)).toEqual({ x: 0, y: 0, width: 3, height: 2 });
  });

  it('reads the kind from the drag type and ignores other drags', () => {
    const drag = (types: string[]) => ({ dataTransfer: { types } }) as unknown as DragEvent;
    expect(draggedKind(drag(['application/x-nestslate-widget-power']))).toBe('power');
    expect(draggedKind(drag(['Files']))).toBeNull();
    expect(draggedKind(drag(['application/x-nestslate-widget-unknown']))).toBeNull();
  });
});
