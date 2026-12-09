import { TestBed } from '@angular/core/testing';
import { WidgetTile } from './widget-tile';
import { WIDGET_ACCENT } from './widget-kind';

/** Tests that a tile takes its accent from the widget kind. */
describe('WidgetTile', () => {
  it('uses the accent colour of its kind', async () => {
    await TestBed.configureTestingModule({ imports: [WidgetTile] }).compileComponents();
    const fixture = TestBed.createComponent(WidgetTile);
    fixture.componentRef.setInput('kind', 'weather');
    fixture.componentRef.setInput('heading', 'Vær');
    fixture.detectChanges();

    const tile = fixture.nativeElement.querySelector('.tile') as HTMLElement;
    expect(tile.style.getPropertyValue('--accent')).toBe(WIDGET_ACCENT.weather);
    expect(fixture.nativeElement.querySelector('h3').textContent).toContain('Vær');
  });
});
