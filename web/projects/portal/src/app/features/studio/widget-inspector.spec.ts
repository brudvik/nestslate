import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { SourcesApi } from '../../core/sources/sources-api';
import { WidgetInspector } from './widget-inspector';

const sources = [
  { id: 'c', kind: 'Calendar', name: 'Familie', host: 'a', fetchedAtUtc: null, error: null },
  { id: 'w', kind: 'Waste', name: 'Tømming', host: 'b', fetchedAtUtc: null, error: null },
];

/** The inspector offers only sources of the widget's kind and stores the choice in its settings. */
describe('WidgetInspector', () => {
  it('chooses a waste source', () => {
    TestBed.configureTestingModule({
      imports: [WidgetInspector, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [{ provide: SourcesApi, useValue: { places: vi.fn() } }],
    });
    const fixture = TestBed.createComponent(WidgetInspector);
    fixture.componentRef.setInput('widget', { id: '1', kind: 'waste', x: 0, y: 0, width: 2, height: 2, settings: {} });
    fixture.componentRef.setInput('others', []);
    fixture.componentRef.setInput('sources', sources);
    const changed = vi.fn();
    fixture.componentInstance.changed.subscribe(changed);
    fixture.detectChanges();

    const select = fixture.nativeElement.querySelector('#widget-source') as HTMLSelectElement;
    const options = [...select.options].map((o) => o.textContent?.trim());
    expect(options).toContain('Tømming');
    expect(options).not.toContain('Familie');

    select.value = 'w';
    select.dispatchEvent(new Event('change'));
    expect(changed).toHaveBeenCalledWith(expect.objectContaining({ settings: { sourceId: 'w' } }));
  });

  it('chooses a power price area', () => {
    TestBed.configureTestingModule({
      imports: [WidgetInspector, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [{ provide: SourcesApi, useValue: { stops: vi.fn() } }],
    });
    const fixture = TestBed.createComponent(WidgetInspector);
    fixture.componentRef.setInput('widget', { id: '2', kind: 'power', x: 0, y: 0, width: 3, height: 2, settings: {} });
    fixture.componentRef.setInput('others', []);
    const changed = vi.fn();
    fixture.componentInstance.changed.subscribe(changed);
    fixture.detectChanges();

    const select = fixture.nativeElement.querySelector('#power-area') as HTMLSelectElement;
    expect(select.options.length).toBe(6);
    select.value = 'NO5';
    select.dispatchEvent(new Event('change'));
    expect(changed).toHaveBeenCalledWith(expect.objectContaining({ settings: { area: 'NO5' } }));
  });

  it('marks a widget private', async () => {
    TestBed.configureTestingModule({
      imports: [WidgetInspector, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [{ provide: SourcesApi, useValue: { places: vi.fn() } }],
    });
    const fixture = TestBed.createComponent(WidgetInspector);
    fixture.componentRef.setInput('widget', { id: '3', kind: 'messages', x: 0, y: 0, width: 3, height: 2, settings: {} });
    fixture.componentRef.setInput('others', []);
    fixture.componentRef.setInput('sources', []);
    const changed = vi.fn();
    fixture.componentInstance.changed.subscribe(changed);
    fixture.detectChanges();
    await fixture.whenStable();

    const box = fixture.nativeElement.querySelector('.private input') as HTMLInputElement;
    expect(box.checked).toBe(false);
    box.click();
    expect(changed).toHaveBeenCalledWith(expect.objectContaining({ settings: { private: true } }));
  });
});
