import { ChangeDetectionStrategy, Component, OnInit, computed, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { filter, map } from 'rxjs';
import { SessionService } from '../../core/auth/session.service';
import { FamilyDirectory } from '../../core/families/family-directory';
import { Icon, IconName } from '../icon';
import { LanguagePicker } from '../language-picker';

/** A link in the side menu. */
interface MenuItem {
  /** Route (relative to the family for family items). */
  path: string;
  /** Translation key of the text. */
  label: string;
  /** Its icon. */
  icon: IconName;
}

/**
 * The frame around every working page of the portal (not setup, sign-in, invitations or Studio, which has its own
 * full-screen workspace): the side menu with the current family's sections, Admin for the site administrator and the
 * account at the bottom, and the routed view filling the rest of the window.
 */
@Component({
  selector: 'ns-shell',
  imports: [FormsModule, RouterLink, RouterLinkActive, RouterOutlet, TranslocoDirective, Icon, LanguagePicker],
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Shell implements OnInit {
  private readonly router = inject(Router);

  /** The session, read by the template. */
  protected readonly session = inject(SessionService);

  /** My families, read by the template. */
  protected readonly directory = inject(FamilyDirectory);

  /** A family's sections. */
  protected readonly familyItems: readonly MenuItem[] = [
    { path: 'boards', label: 'nav.boards', icon: 'boards' },
    { path: 'screens', label: 'nav.screens', icon: 'screens' },
    { path: 'messages', label: 'nav.messages', icon: 'messages' },
    { path: 'lists', label: 'nav.lists', icon: 'lists' },
    { path: 'meals', label: 'nav.meals', icon: 'meals' },
    { path: 'occasions', label: 'nav.occasions', icon: 'occasions' },
    { path: 'photos', label: 'nav.photos', icon: 'photos' },
    { path: 'sources', label: 'nav.sources', icon: 'sources' },
    { path: 'smarthome', label: 'nav.smartHome', icon: 'smartHome' },
    { path: 'members', label: 'nav.members', icon: 'members' },
  ];

  /** NestSlate Admin's sections. */
  protected readonly adminItems: readonly MenuItem[] = [
    { path: '/admin/overview', label: 'admin.overview', icon: 'overview' },
    { path: '/admin/family-admins', label: 'admin.familyAdmins', icon: 'admins' },
    { path: '/admin/email', label: 'admin.email', icon: 'mail' },
    { path: '/admin/sources', label: 'admin.sources', icon: 'data' },
  ];

  private readonly url = toSignal(
    this.router.events.pipe(filter((e) => e instanceof NavigationEnd), map(() => this.router.url)),
    { initialValue: this.router.url },
  );

  /** The family in the address, if any. */
  private readonly routeFamily = computed(() => /^\/families\/([^/?#]+)/.exec(this.url())?.[1] ?? null);

  /** The family the menu shows: the one in the address, else the one last worked in. */
  protected readonly current = computed(() => {
    const id = this.routeFamily();
    const families = this.directory.families();
    return families.find((f) => f.id === id) ?? (this.directory.loaded() ? this.directory.preferred() : null);
  });

  constructor() {
    effect(() => {
      const id = this.routeFamily();
      if (id && id !== 'new') this.directory.remember(id);
    });
  }

  /** Loads my families for the menu. */
  async ngOnInit(): Promise<void> {
    if (!this.directory.loaded()) await this.directory.load().catch(() => undefined);
  }

  /**
   * Opens the same section in another family.
   * @param id The family.
   */
  protected switchTo(id: string): void {
    const section = /^\/families\/[^/]+\/([a-z]+)/.exec(this.url())?.[1] ?? 'boards';
    void this.router.navigate(['/families', id, section]);
  }

  /** Signs out and returns to the sign-in page. */
  protected async signOut(): Promise<void> {
    await this.session.signOut();
    this.directory.clear();
    await this.router.navigateByUrl('/sign-in');
  }
}
