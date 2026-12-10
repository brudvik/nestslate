import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { SessionService } from '../../core/auth/session.service';
import { FamilyDirectory } from '../../core/families/family-directory';
import { Shell } from './shell';

/** The side menu shows the family's sections to family members, and Admin only to the site administrator. */
describe('Shell', () => {
  function render(siteAdmin: boolean) {
    const families = signal([{ id: 'f1', name: 'Familien Berg', role: 'Admin', memberCount: 3 }]);
    TestBed.configureTestingModule({
      imports: [Shell, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
      providers: [
        provideRouter([]),
        {
          provide: SessionService,
          useValue: { me: () => ({ displayName: 'Kari' }), isSiteAdmin: () => siteAdmin, isFamilyAdmin: () => !siteAdmin, signOut: vi.fn() },
        },
        {
          provide: FamilyDirectory,
          useValue: { families: siteAdmin ? signal([]) : families, loaded: () => true, load: vi.fn(), preferred: () => families()[0], remember: vi.fn(), clear: vi.fn() },
        },
      ],
    });
    const fixture = TestBed.createComponent(Shell);
    fixture.detectChanges();
    return [...(fixture.nativeElement as HTMLElement).querySelectorAll('nav a')].map((a) => a.getAttribute('href'));
  }

  it('shows the family sections to a family administrator', () => {
    const links = render(false);
    expect(links).toEqual(expect.arrayContaining(['/families/f1/boards', '/families/f1/screens', '/families/f1/members', '/families/new']));
    expect(links).not.toContain('/admin/overview');
  });

  it('shows Admin to the site administrator', () => {
    const links = render(true);
    expect(links).toEqual(expect.arrayContaining(['/admin/overview', '/admin/email', '/account']));
    expect(links.some((l) => l?.startsWith('/families/'))).toBe(false);
  });
});
