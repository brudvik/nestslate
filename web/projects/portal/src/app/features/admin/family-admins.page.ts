import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { CreatedInvitation, FamiliesApi, FamilyAdministratorOverview, Person } from '../../core/families/families-api';
import { errorKey } from '../../core/http/api-error';
import { ShareInvitation } from '../../shared/share-invitation';
import { TopBar } from '../../shared/top-bar';
import { AdminTabs } from './admin-tabs';

/**
 * NestSlate Admin › Family administrators: invite them (link, QR code or e-mail), see who they are and open
 * invitations, revoke invitations and take the role away. Never shows what is inside their families.
 */
@Component({
  selector: 'ns-family-admins-page',
  imports: [DatePipe, FormsModule, TranslocoDirective, TopBar, AdminTabs, ShareInvitation],
  templateUrl: './family-admins.page.html',
  styleUrl: './email-settings.page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyAdminsPage implements OnInit {
  private readonly api = inject(FamiliesApi);

  /** Administrators and open invitations; `null` while loading. */
  protected readonly overview = signal<FamilyAdministratorOverview | null>(null);

  /** Optional address for the next invitation. */
  protected readonly email = signal('');

  /** The invitation just created, shown for sharing. */
  protected readonly created = signal<CreatedInvitation | null>(null);

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads the overview. */
  ngOnInit(): Promise<void> {
    return this.run(() => this.load());
  }

  /** Creates an invitation and shows it for sharing. */
  protected invite(): Promise<void> {
    return this.run(async () => {
      this.created.set(await this.api.inviteFamilyAdmin(this.email().trim() || null));
      this.email.set('');
      await this.load();
    });
  }

  /**
   * Revokes an open invitation.
   * @param id The invitation.
   */
  protected revoke(id: string): Promise<void> {
    return this.run(async () => {
      await this.api.revokeFamilyAdminInvitation(id);
      await this.load();
    });
  }

  /**
   * Takes the family administrator role away; their families are kept.
   * @param person The family administrator.
   */
  protected removeRole(person: Person): Promise<void> {
    return this.run(async () => {
      await this.api.removeFamilyAdmin(person.userId);
      await this.load();
    });
  }

  private async load(): Promise<void> {
    this.overview.set(await this.api.familyAdmins());
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await action();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
