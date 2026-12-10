import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { UpdateView, UpdatesApi } from '../../core/admin/updates-api';
import { UpdatePanel } from './update-panel';

const available: UpdateView = {
  running: '1.0.0', latest: '1.1.0', available: true, notesUrl: 'https://github.com/brudvik/nestslate/releases/tag/v1.1.0',
  checkedAtUtc: '2026-12-10T08:00:00Z', phase: 'Idle', error: null, updaterRunning: true, platform: 'windows-iis',
};

/** Installing asks twice, and sends the release the administrator saw; without the updater there is nothing to press. */
describe('UpdatePanel', () => {
  function setup(view: UpdateView) {
    const install = vi.fn(async () => undefined);
    TestBed.configureTestingModule({
      imports: [UpdatePanel, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [{ provide: UpdatesApi, useValue: { status: vi.fn(async () => view), check: vi.fn(async () => undefined), install } }],
    });
    const fixture = TestBed.createComponent(UpdatePanel);
    return { fixture, install };
  }

  async function render(fixture: ReturnType<typeof setup>['fixture']) {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }

  it('confirms before installing the latest release', async () => {
    vi.useFakeTimers();
    const { fixture, install } = setup(available);
    await render(fixture);
    const buttons = () => [...fixture.nativeElement.querySelectorAll('button')] as HTMLButtonElement[];
    expect(buttons()).toHaveLength(2);

    buttons()[1].click();
    fixture.detectChanges();
    expect(install).not.toHaveBeenCalled();
    buttons()[1].click();
    await Promise.resolve();
    expect(install).toHaveBeenCalledWith('1.1.0');
    vi.useRealTimers();
  });

  it('offers nothing without the updater', async () => {
    const { fixture } = setup({ ...available, updaterRunning: false });
    await render(fixture);
    expect(fixture.nativeElement.querySelectorAll('button')).toHaveLength(0);
  });
});
