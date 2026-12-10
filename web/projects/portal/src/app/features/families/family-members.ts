import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionService } from '../../core/auth/session.service';
import { FamiliesApi, FamilyRole, Member } from '../../core/families/families-api';
import { FamilyDirectory } from '../../core/families/family-directory';
import { errorKey } from '../../core/http/api-error';
import { PageHeader } from '../../shared/page-header';
import { FamilyContext } from './family-context';
import { InviteMember } from './invite-member';
import { LocalDatePipe } from '../../shared/local-date.pipe';

/**
 * A family's members (`/families/:id/members`) with open invitations, and for administrators changing roles,
 * removing members, revoking invitations and inviting in the panel beside. Anyone can leave, except the last
 * administrator.
 */
@Component({
  selector: 'ns-family-members',
  imports: [LocalDatePipe, TranslocoDirective, PageHeader, InviteMember],
  templateUrl: './family-members.html',
  styles: `
    :host { display: contents; }
    .fill { height: 100%; }
    .fill:not(.ns-split) { display: flex; flex-direction: column; }
    .list { flex: 1; min-height: 0; overflow-y: auto; }
    .sub { margin: 18px 18px 6px; font-size: 13px; font-weight: 700; letter-spacing: 0.06em; text-transform: uppercase; color: var(--ns-muted); }
    .you { font-weight: 500; }
    .inline { margin: 12px 18px; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyMembers {
  private readonly api = inject(FamiliesApi);
  private readonly router = inject(Router);
  private readonly session = inject(SessionService);
  private readonly directory = inject(FamilyDirectory);

  /** The family, read by the template. */
  protected readonly context = inject(FamilyContext);

  /** My account id. */
  protected readonly myId = computed(() => this.session.me()?.id);

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /**
   * Makes a member an administrator or the other way round.
   * @param member The member.
   * @param role The new role.
   */
  protected changeRole(member: Member, role: FamilyRole): Promise<void> {
    return this.run(async () => {
      await this.api.changeRole(this.context.id(), member.userId, role);
      await this.context.reload();
    });
  }

  /**
   * Removes a member, or leaves when it is me.
   * @param member The member.
   */
  protected remove(member: Member): Promise<void> {
    return this.run(async () => {
      await this.api.removeMember(this.context.id(), member.userId);
      if (member.userId === this.myId()) {
        await this.directory.load();
        await this.router.navigateByUrl('/');
      } else {
        await this.context.reload();
      }
    });
  }

  /**
   * Revokes an open invitation.
   * @param invitationId The invitation.
   */
  protected revoke(invitationId: string): Promise<void> {
    return this.run(async () => {
      await this.api.revoke(this.context.id(), invitationId);
      await this.context.reload();
    });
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
