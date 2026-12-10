import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { SystemApi, SystemOverview } from '../../core/admin/system-api';
import { errorKey } from '../../core/http/api-error';
import { PageHeader } from '../../shared/page-header';
import { LocalDatePipe } from '../../shared/local-date.pipe';
import { UpdatePanel } from './update-panel';

/**
 * NestSlate Admin › Overview: version, database and usage in numbers. When a new version needs new tables, the site
 * administrator applies them here, with a database administrator account that is sent once and never stored.
 */
@Component({
  selector: 'ns-system-overview-page',
  imports: [LocalDatePipe, FormsModule, TranslocoDirective, PageHeader, UpdatePanel],
  templateUrl: './system-overview.page.html',
  styleUrl: './system-overview.page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SystemOverviewPage implements OnInit {
  private readonly api = inject(SystemApi);

  /** The overview; `null` while loading. */
  protected readonly overview = signal<SystemOverview | null>(null);

  /** Database administrator account; empty uses the application's own. */
  protected readonly adminUser = signal('');

  /** Its password; cleared after every attempt. */
  protected readonly adminPassword = signal('');

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last success message, or `null`. */
  protected readonly notice = signal<string | null>(null);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads the overview. */
  ngOnInit(): Promise<void> {
    return this.run(async () => this.overview.set(await this.api.overview()));
  }

  /** Applies pending migrations, forgets the password and reloads. */
  protected migrate(): Promise<void> {
    return this.run(async () => {
      try {
        await this.api.migrate(this.adminUser().trim(), this.adminPassword());
      } finally {
        this.adminPassword.set('');
      }
      this.overview.set(await this.api.overview());
      this.notice.set('system.migrated');
    });
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await action();
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.busy.set(false);
    }
  }
}
