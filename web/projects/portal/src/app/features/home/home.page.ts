import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionService } from '../../core/auth/session.service';
import { FamiliesApi } from '../../core/families/families-api';
import { FamilyDirectory } from '../../core/families/family-directory';
import { errorKey } from '../../core/http/api-error';
import { LanguageService } from '../../core/i18n/language.service';
import { PageHeader } from '../../shared/page-header';

/**
 * Where the portal starts. With a family, it opens that family's boards straight away (the one last worked in); the
 * site administrator goes to Admin. Without a family it welcomes the person: family administrators create one here,
 * members are told to wait for an invitation. Also `/families/new`, where it only creates.
 */
@Component({
  selector: 'ns-home-page',
  imports: [FormsModule, TranslocoDirective, PageHeader],
  template: `
    <section class="ns-view" *transloco="let t">
      <ns-page-header [heading]="creating() ? t('nav.newFamily') : t('home.welcome', { name: session.me()?.displayName })" />
      <div class="ns-view-body">
        @if (ready()) {
          <section class="ns-panel start">
            <header class="ns-panel-head"><h2>{{ t(session.isFamilyAdmin() ? 'families.newTitle' : 'families.title') }}</h2></header>
            <div class="ns-panel-body">
              @if (session.isFamilyAdmin()) {
                <p class="ns-muted">{{ t('families.newLead') }}</p>
                <form class="ns-form" (ngSubmit)="create()">
                  <div>
                    <label for="family-name">{{ t('families.newName') }}</label>
                    <input id="family-name" name="name" maxlength="120" required [placeholder]="t('families.newPlaceholder')"
                      [ngModel]="name()" (ngModelChange)="name.set($event)" />
                  </div>
                  <button class="ns-button" type="submit" [disabled]="busy() || !name().trim()">{{ t('families.create') }}</button>
                </form>
              } @else {
                <p class="ns-muted">{{ t('families.none') }}</p>
              }
              @if (error(); as key) {
                <p class="ns-error" role="alert">{{ t(key) }}</p>
              }
            </div>
          </section>
        }
      </div>
    </section>
  `,
  styles: `
    :host { display: contents; }
    .start { max-width: 520px; }
    form .ns-button { align-self: flex-start; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomePage implements OnInit {
  private readonly api = inject(FamiliesApi);
  private readonly router = inject(Router);
  private readonly language = inject(LanguageService);
  private readonly directory = inject(FamilyDirectory);

  /** The session, read by the template. */
  protected readonly session = inject(SessionService);

  /** Set by the route data for `/families/new`: create, never redirect. */
  readonly creating = input(false);

  /** Whether to show the page (not while deciding where to go). */
  protected readonly ready = signal(false);

  /** Name for a new family. */
  protected readonly name = signal('');

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Opens the right place, or shows the welcome. */
  async ngOnInit(): Promise<void> {
    if (!this.creating()) {
      if (this.session.isSiteAdmin()) {
        await this.router.navigateByUrl('/admin/overview', { replaceUrl: true });
        return;
      }
      try {
        if (!this.directory.loaded()) await this.directory.load();
      } catch (e) {
        this.error.set(errorKey(e));
      }
      const family = this.directory.preferred();
      if (family) {
        await this.router.navigate(['/families', family.id, 'boards'], { replaceUrl: true });
        return;
      }
    }
    this.ready.set(true);
  }

  /** Creates a family and opens it. */
  protected async create(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const { id } = await this.api.create(this.name().trim(), this.language.current());
      await this.directory.load();
      await this.router.navigate(['/families', id, 'boards']);
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
