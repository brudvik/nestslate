import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';

/** Navigation between NestSlate Admin's pages. */
@Component({
  selector: 'ns-admin-tabs',
  imports: [RouterLink, RouterLinkActive, TranslocoDirective],
  template: `
    <nav *transloco="let t" [attr.aria-label]="t('admin.title')">
      <a routerLink="/admin/overview" routerLinkActive="active" ariaCurrentWhenActive="page">{{ t('admin.overview') }}</a>
      <a routerLink="/admin/family-admins" routerLinkActive="active" ariaCurrentWhenActive="page">{{ t('admin.familyAdmins') }}</a>
      <a routerLink="/admin/email" routerLinkActive="active" ariaCurrentWhenActive="page">{{ t('admin.email') }}</a>
      <a routerLink="/admin/sources" routerLinkActive="active" ariaCurrentWhenActive="page">{{ t('admin.sources') }}</a>
    </nav>
  `,
  styles: `
    nav { display: flex; gap: 4px; flex-wrap: wrap; border-bottom: 1px solid var(--ns-line); }
    a { padding: 10px 14px; border-bottom: 3px solid transparent; color: var(--ns-muted); font-weight: 600; text-decoration: none; }
    a.active { border-bottom-color: var(--ns-primary); color: var(--ns-ink); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminTabs {}
