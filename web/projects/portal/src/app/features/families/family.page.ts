import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionService } from '../../core/auth/session.service';
import { FamiliesApi, FamilyDetails, FamilyRole, Member } from '../../core/families/families-api';
import { errorKey } from '../../core/http/api-error';
import { TopBar } from '../../shared/top-bar';
import { FamilyDashboards } from './family-dashboards';
import { FamilySources } from './family-sources';
import { FamilyDevices } from './family-devices';
import { InviteMember } from './invite-member';

/**
 * One family (`/families/:id`): its members, and for administrators inviting, changing roles, removing members and
 * revoking open invitations. Anyone can leave, except the last administrator.
 */
@Component({
  selector: 'ns-family-page',
  imports: [DatePipe, RouterLink, TranslocoDirective, TopBar, InviteMember, FamilyDevices, FamilyDashboards, FamilySources],
  templateUrl: './family.page.html',
  styleUrl: './family.page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyPage implements OnInit {
  private readonly api = inject(FamiliesApi);
  private readonly router = inject(Router);
  private readonly session = inject(SessionService);

  /** The family id from the route. */
  readonly id = input.required<string>();

  /** The family; `null` while loading. */
  protected readonly family = signal<FamilyDetails | null>(null);

  /** Whether I am an administrator here. */
  protected readonly isAdmin = computed(() => this.family()?.myRole === 'Admin');

  /** My account id. */
  protected readonly myId = computed(() => this.session.me()?.id);

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads the family. */
  ngOnInit(): Promise<void> {
    return this.run(() => this.load());
  }

  /** Reloads the family, for example after an invitation was created. */
  protected reload(): Promise<void> {
    return this.run(() => this.load());
  }

  /**
   * Makes a member an administrator or the other way round.
   * @param member The member.
   * @param role The new role.
   */
  protected changeRole(member: Member, role: FamilyRole): Promise<void> {
    return this.run(async () => {
      await this.api.changeRole(this.id(), member.userId, role);
      await this.load();
    });
  }

  /**
   * Removes a member, or leaves when it is me.
   * @param member The member.
   */
  protected remove(member: Member): Promise<void> {
    return this.run(async () => {
      await this.api.removeMember(this.id(), member.userId);
      if (member.userId === this.myId()) await this.router.navigateByUrl('/');
      else await this.load();
    });
  }

  /**
   * Revokes an open invitation.
   * @param invitationId The invitation.
   */
  protected revoke(invitationId: string): Promise<void> {
    return this.run(async () => {
      await this.api.revoke(this.id(), invitationId);
      await this.load();
    });
  }

  private async load(): Promise<void> {
    this.family.set(await this.api.get(this.id()));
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
