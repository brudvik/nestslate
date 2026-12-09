import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionService } from '../../core/auth/session.service';
import { FamiliesApi, FamilySummary } from '../../core/families/families-api';
import { errorKey } from '../../core/http/api-error';
import { LanguageService } from '../../core/i18n/language.service';

/** My families, and for family administrators a form to create one. */
@Component({
  selector: 'ns-family-list',
  imports: [FormsModule, RouterLink, TranslocoDirective],
  template: `
    <section class="card" *transloco="let t">
      <h2>{{ t('families.title') }}</h2>
      @if (families().length) {
        <ul>
          @for (f of families(); track f.id) {
            <li>
              <a [routerLink]="['/families', f.id]">
                <strong>{{ f.name }}</strong>
                <small>{{ t('families.summary', { count: f.memberCount }) }} · {{ t(f.role === 'Admin' ? 'family.roleAdmin' : 'family.roleMember') }}</small>
              </a>
            </li>
          }
        </ul>
        <a class="ns-button secondary" routerLink="/connect">{{ t('devices.connect') }}</a>
      } @else if (loaded()) {
        <p class="muted">{{ t(session.isFamilyAdmin() ? 'families.noneAdmin' : 'families.none') }}</p>
      }
      @if (session.isFamilyAdmin()) {
        <form class="create" (ngSubmit)="create()">
          <div>
            <label for="family-name">{{ t('families.newName') }}</label>
            <input id="family-name" name="name" maxlength="120" required [placeholder]="t('families.newPlaceholder')"
              [ngModel]="name()" (ngModelChange)="name.set($event)" />
          </div>
          <button class="ns-button" type="submit" [disabled]="busy() || !name().trim()">{{ t('families.create') }}</button>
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
    ul { list-style: none; margin: 0; padding: 0; }
    ul + a { align-self: flex-start; }
    li a { display: flex; flex-direction: column; padding: 10px 0; border-bottom: 1px solid var(--ns-line); text-decoration: none; color: inherit; }
    small, .muted { color: var(--ns-muted); }
    .muted { margin: 0; }
    .create { display: flex; align-items: flex-end; gap: 10px; flex-wrap: wrap; }
    .create > div { flex: 1 1 220px; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyList implements OnInit {
  private readonly api = inject(FamiliesApi);
  private readonly router = inject(Router);
  private readonly language = inject(LanguageService);

  /** The session, read by the template. */
  protected readonly session = inject(SessionService);

  /** My families. */
  protected readonly families = signal<FamilySummary[]>([]);

  /** Whether the list has loaded once. */
  protected readonly loaded = signal(false);

  /** Name for a new family. */
  protected readonly name = signal('');

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads my families. */
  async ngOnInit(): Promise<void> {
    try {
      this.families.set(await this.api.list());
      this.loaded.set(true);
    } catch (e) {
      this.error.set(errorKey(e));
    }
  }

  /** Creates a family and opens it. */
  protected async create(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const { id } = await this.api.create(this.name().trim(), this.language.current());
      await this.router.navigate(['/families', id]);
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
