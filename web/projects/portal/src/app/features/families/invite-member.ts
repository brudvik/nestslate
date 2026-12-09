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
    <section class="card" *transloco="let t">
      <h2>{{ t('family.inviteTitle') }}</h2>
      @if (created(); as invitation) {
        <ns-share-invitation [invitation]="invitation" />
        <button class="ns-button secondary" type="button" (click)="created.set(null)">{{ t('family.inviteAnother') }}</button>
      } @else {
        <form (ngSubmit)="invite()">
          <fieldset class="roles">
            <legend>{{ t('family.role') }}</legend>
            <label><input type="radio" name="role" value="Member" [ngModel]="role()" (ngModelChange)="role.set($event)" /> {{ t('family.roleMember') }}</label>
            <label><input type="radio" name="role" value="Admin" [ngModel]="role()" (ngModelChange)="role.set($event)" /> {{ t('family.roleAdmin') }}</label>
          </fieldset>
          <label for="invite-member-email">{{ t('family.inviteEmail') }}</label>
          <input id="invite-member-email" name="email" type="email" [ngModel]="email()" (ngModelChange)="email.set($event)" />
          <p class="hint">{{ t('family.inviteEmailHint') }}</p>
          <button class="ns-button" type="submit" [disabled]="busy()">{{ t('family.inviteCreate') }}</button>
        </form>
      }
      @if (error(); as key) {
        <p class="ns-error" role="alert">{{ t(key) }}</p>
      }
    </section>
  `,
  styles: `
    .card { display: flex; flex-direction: column; gap: 14px; padding: 22px; border: 1px solid var(--ns-line);
      border-radius: var(--ns-radius); background: var(--ns-surface); }
    h2 { font-size: 20px; }
    form { display: flex; flex-direction: column; gap: 10px; align-items: flex-start; }
    form input[type='email'] { width: 100%; }
    .roles { display: flex; gap: 18px; margin: 0; padding: 0; border: 0; }
    .roles legend { margin-bottom: 6px; font-weight: 600; }
    .roles label { display: flex; align-items: center; gap: 6px; font-weight: 400; }
    .roles input { width: auto; }
    .hint { margin: -4px 0 0; font-size: 14px; color: var(--ns-muted); }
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
