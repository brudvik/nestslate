import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { SystemApi, SystemOverview } from '../../core/admin/system-api';
import { UpdatesApi } from '../../core/admin/updates-api';
import { SessionService } from '../../core/auth/session.service';
import { SystemOverviewPage } from './system-overview.page';

const pending: SystemOverview = {
  version: '0.1.0', runtime: '.NET 10', startedAtUtc: '2026-12-09T20:00:00Z', users: 3, counts: null,
  database: { version: '8.4.3', target: 'app@db:3306/nestslate', fromConfiguration: false, pending: ['20261209_Sources'] },
};

const idle = { running: '0.1.0', latest: null, available: false, notesUrl: null, checkedAtUtc: null, phase: 'Idle', error: null,
  updaterRunning: false, platform: null };

/** The overview offers to update the database when tables are missing, and forgets the password afterwards. */
describe('SystemOverviewPage', () => {
  it('updates the database and clears the password', async () => {
    const migrate = vi.fn(async () => undefined);
    const overview = vi.fn().mockResolvedValueOnce(pending).mockResolvedValueOnce({ ...pending, database: { ...pending.database, pending: [] } });
    TestBed.configureTestingModule({
      imports: [SystemOverviewPage, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [
        provideRouter([]),
        { provide: SessionService, useValue: { me: () => null, signedIn: () => true, isSiteAdmin: () => true, signOut: vi.fn() } },
        { provide: SystemApi, useValue: { overview, migrate } },
        { provide: UpdatesApi, useValue: { status: vi.fn(async () => idle), check: vi.fn(), install: vi.fn() } },
      ],
    });
    const fixture = TestBed.createComponent(SystemOverviewPage);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('20261209_Sources');

    const page = fixture.componentInstance as unknown as { adminUser: { set(v: string): void }; adminPassword: { set(v: string): void; (): string }; migrate(): Promise<void> };
    page.adminUser.set('root');
    page.adminPassword.set('hemmelig');
    await page.migrate();
    fixture.detectChanges();
    expect(migrate).toHaveBeenCalledWith('root', 'hemmelig');
    expect(page.adminPassword()).toBe('');
    expect(fixture.nativeElement.querySelector('.warning')).toBeNull();
  });
});
