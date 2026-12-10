import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { CreatedInvitation, FamiliesApi, FamilyRole } from '../../core/families/families-api';
import { errorKey } from '../../core/http/api-error';
import { ShareInvitation } from '../../shared/share-invitation';

/**
 * Invites someone to a family: choose a role, optionally an e-mail address (sent when NestSlate has an e-mail server),
 * then share the link or QR code that appears.
 */
@Component({
  selector: 'ns-invite-member',
  imports: [FormsModule, TranslocoDirective, ShareInvitation],
  template: `
    <section class="ns-panel" *transloco="let t">
      <header class="ns-panel-head"><h2>{{ t('family.inviteTitle') }}</h2></header>
      <div class="ns-panel-body">
        @if (created(); as invitation) {
          <ns-share-invitation [invitation]="invitation" />
          <button class="ns-button secondary" type="button" (click)="created.set(null)">{{ t('family.inviteAnother') }}</button>
        } @else {
          <form class="ns-form" (ngSubmit)="invite()">
            <fieldset class="roles">
              <legend>{{ t('family.role') }}</legend>
              <label><input type="radio" name="role" value="Member" [ngModel]="role()" (ngModelChange)="role.set($event)" /> {{ t('family.roleMember') }}</label>
              <label><input type="radio" name="role" value="Admin" [ngModel]="role()" (ngModelChange)="role.set($event)" /> {{ t('family.roleAdmin') }}</label>
            </fieldset>
            <div>
              <label for="invite-member-email">{{ t('family.inviteEmail') }}</label>
              <input id="invite-member-email" name="email" type="email" [ngModel]="email()" (ngModelChange)="email.set($event)" />
            </div>
            <p class="ns-hint">{{ t('family.inviteEmailHint') }}</p>
            <button class="ns-button" type="submit" [disabled]="busy()">{{ t('family.inviteCreate') }}</button>
          </form>
        }
        @if (error(); as key) {
          <p class="ns-error" role="alert">{{ t(key) }}</p>
        }
      </div>
    </section>
  `,
  styles: `
    :host { display: flex; flex-direction: column; min-height: 0; }
    :host > .ns-panel { flex: 1; }
    form .ns-button { align-self: flex-start; }
    .roles { display: flex; gap: 18px; margin: 0; padding: 0; border: 0; }
    .roles legend { margin-bottom: 6px; font-size: 14px; font-weight: 600; }
    .roles label { display: flex; align-items: center; gap: 6px; margin: 0; font-weight: 400; }
    .roles input { width: auto; min-height: 0; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InviteMember {
  private readonly api = inject(FamiliesApi);

  /** The family. */
  readonly familyId = input.required<string>();

  /** Emitted after an invitation is created, so the list of open invitations can reload. */
  readonly invited = output<void>();

  /** The role to give. */
  protected readonly role = signal<FamilyRole>('Member');

  /** Optional address. */
  protected readonly email = signal('');

  /** The invitation just created, shown for sharing. */
  protected readonly created = signal<CreatedInvitation | null>(null);

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Creates the invitation. */
  protected async invite(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      this.created.set(await this.api.invite(this.familyId(), this.role(), this.email().trim() || null));
      this.email.set('');
      this.invited.emit();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
