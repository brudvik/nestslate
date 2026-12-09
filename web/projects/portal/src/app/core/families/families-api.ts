import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Json } from '../auth/webauthn';

/** A role in a family. */
export type FamilyRole = 'Member' | 'Admin';

/** A family in the list of one's families. */
export interface FamilySummary {
  /** The family. */
  id: string;
  /** Its name. */
  name: string;
  /** My role in it. */
  role: FamilyRole;
  /** How many members it has. */
  memberCount: number;
}

/** A member with name. */
export interface Member {
  /** The account. */
  userId: string;
  /** Name shown in the app. */
  displayName: string;
  /** E-mail address. */
  email: string;
  /** Role in the family. */
  role: FamilyRole;
  /** When they joined (ISO 8601). */
  joinedAtUtc: string;
}

/** An open invitation (never the link: it is shown once, when created). */
export interface PendingInvitation {
  /** The invitation. */
  id: string;
  /** The role it gives (family invitations). */
  role?: FamilyRole;
  /** The address it was e-mailed to, if any. */
  email: string | null;
  /** When it was created. */
  createdAtUtc: string;
  /** When it stops working. */
  expiresAtUtc: string;
}

/** A family as one of its members sees it. */
export interface FamilyDetails {
  /** The family. */
  id: string;
  /** Its name. */
  name: string;
  /** My role. */
  myRole: FamilyRole;
  /** The members. */
  members: Member[];
  /** Open invitations (administrators only). */
  invitations: PendingInvitation[];
}

/** A new invitation: the only time its link is available. */
export interface CreatedInvitation {
  /** The invitation. */
  id: string;
  /** The link to share. */
  link: string;
  /** When it stops working. */
  expiresAtUtc: string;
  /** Whether it was also e-mailed. */
  emailed: boolean;
}

/** What the invitation page shows. */
export interface InvitationPreview {
  /** `FamilyMember` or `FamilyAdministrator`. */
  purpose: 'FamilyMember' | 'FamilyAdministrator';
  /** The family's name, for family invitations. */
  familyName: string | null;
  /** The inviter's name. */
  invitedBy: string;
  /** The role in the family. */
  role: FamilyRole;
  /** The address it was sent to, if any. */
  email: string | null;
  /** Why it cannot be used, or `null`. */
  problem: string | null;
}

/** A person (family administrators in Admin). */
export interface Person {
  /** The account. */
  userId: string;
  /** Name. */
  displayName: string;
  /** E-mail address. */
  email: string;
}

/** NestSlate Admin's overview of family administrators. */
export interface FamilyAdministratorOverview {
  /** The family administrators. */
  administrators: Person[];
  /** Open invitations. */
  invitations: PendingInvitation[];
}

/** Typed calls for families, invitations and NestSlate Admin's family administrators. */
@Injectable({ providedIn: 'root' })
export class FamiliesApi {
  private readonly http = inject(HttpClient);

  /** @returns My families. */
  list = (): Promise<FamilySummary[]> => firstValueFrom(this.http.get<FamilySummary[]>('/api/families'));

  /** @returns The new family's id. */
  create = (name: string, locale: string): Promise<{ id: string }> => this.post('/api/families', { name, locale });

  /** @returns The family, if I am a member. */
  get = (id: string): Promise<FamilyDetails> => firstValueFrom(this.http.get<FamilyDetails>(`/api/families/${id}`));

  /** Removes a member (or leaves, for oneself). */
  removeMember = (familyId: string, userId: string): Promise<void> =>
    firstValueFrom(this.http.delete<void>(`/api/families/${familyId}/members/${userId}`));

  /** Changes a member's role. */
  changeRole = (familyId: string, userId: string, role: FamilyRole): Promise<void> =>
    firstValueFrom(this.http.put<void>(`/api/families/${familyId}/members/${userId}/role`, { role }));

  /** @returns A new family invitation with its link. */
  invite = (familyId: string, role: FamilyRole, email: string | null): Promise<CreatedInvitation> =>
    this.post(`/api/families/${familyId}/invitations`, { role, email });

  /** Revokes a family invitation. */
  revoke = (familyId: string, invitationId: string): Promise<void> =>
    firstValueFrom(this.http.delete<void>(`/api/families/${familyId}/invitations/${invitationId}`));

  /** @returns What an invitation link gives; rejects with 404 for an unknown link. */
  preview = (token: string): Promise<InvitationPreview> =>
    firstValueFrom(this.http.get<InvitationPreview>(`/api/invitations/${encodeURIComponent(token)}`));

  /** @returns WebAuthn creation options for a new account accepting the invitation. */
  acceptOptions = (token: string, email: string, displayName: string): Promise<Json> =>
    this.post(`/api/invitations/${encodeURIComponent(token)}/passkey/options`, { email, displayName });

  /** Creates the account with the passkey, uses the invitation and signs in. */
  accept = (token: string, credential: Json, locale: string): Promise<void> =>
    this.post(`/api/invitations/${encodeURIComponent(token)}/accept`, { credential, locale });

  /** Uses the invitation for the signed-in account. */
  join = (token: string): Promise<void> => this.post(`/api/invitations/${encodeURIComponent(token)}/join`, {});

  /** @returns Family administrators and open invitations (site administrator). */
  familyAdmins = (): Promise<FamilyAdministratorOverview> =>
    firstValueFrom(this.http.get<FamilyAdministratorOverview>('/api/admin/family-admins'));

  /** @returns A new family administrator invitation with its link. */
  inviteFamilyAdmin = (email: string | null): Promise<CreatedInvitation> => this.post('/api/admin/family-admins/invitations', { email });

  /** Revokes a family administrator invitation. */
  revokeFamilyAdminInvitation = (id: string): Promise<void> =>
    firstValueFrom(this.http.delete<void>(`/api/admin/family-admins/invitations/${id}`));

  /** Takes the family administrator role away (families and memberships are kept). */
  removeFamilyAdmin = (userId: string): Promise<void> => firstValueFrom(this.http.delete<void>(`/api/admin/family-admins/${userId}`));

  private post<T>(url: string, body: object): Promise<T> {
    return firstValueFrom(this.http.post<T>(url, body));
  }
}
