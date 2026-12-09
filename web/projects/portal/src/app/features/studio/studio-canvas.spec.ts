import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { BoardWidget } from 'widgets';
import { StudioCanvas } from './studio-canvas';

/** Dragging snaps to cells and only reports places the server accepts. */
describe('StudioCanvas', () => {
  const clock: BoardWidget = { id: 'a', kind: 'clock', x: 0, y: 0, width: 2, height: 2, settings: {} };
  const waste: BoardWidget = { id: 'b', kind: 'waste', x: 4, y: 0, width: 2, height: 2, settings: {} };

  function setup() {
    TestBed.configureTestingModule({ imports: [StudioCanvas, TranslocoTestingModule.forRoot({ langs: { nb: {} } })] });
    const fixture = TestBed.createComponent(StudioCanvas);
    fixture.componentRef.setInput('widgets', [clock, waste]);
    fixture.detectChanges();
    const surface = fixture.nativeElement.querySelector('.surface') as HTMLElement;
    // 1200 × 800 px: one cell is 100 × 100.
    surface.getBoundingClientRect = () => ({ width: 1200, height: 800, left: 0, top: 0 }) as DOMRect;
    const moved: { id: string; cells: unknown }[] = [];
    fixture.componentInstance.moved.subscribe((m) => moved.push(m));
    const widget = fixture.nativeElement.querySelector('.widget') as HTMLElement;
    widget.setPointerCapture = () => undefined;
    return { fixture, surface, widget, moved };
  }

  const pointer = (type: string, x: number, y: number) => new PointerEvent(type, { clientX: x, clientY: y, bubbles: true, pointerId: 1 });

  it('moves a widget by whole cells', () => {
    const { surface, widget, moved } = setup();
    widget.dispatchEvent(pointer('pointerdown', 50, 50));
    surface.dispatchEvent(pointer('pointermove', 260, 340));
    surface.dispatchEvent(pointer('pointerup', 260, 340));
    expect(moved).toEqual([{ id: 'a', cells: { x: 2, y: 3, width: 2, height: 2 } }]);
  });

  it('does not take a place on top of another widget', () => {
    const { surface, widget, moved } = setup();
    widget.dispatchEvent(pointer('pointerdown', 50, 50));
    surface.dispatchEvent(pointer('pointermove', 450, 50));
    surface.dispatchEvent(pointer('pointerup', 450, 50));
    expect(moved).toEqual([]);
  });
});
