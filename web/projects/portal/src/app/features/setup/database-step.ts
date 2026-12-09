import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { AuthApi, DatabaseSetup } from '../../core/auth/auth-api';
import { errorKey } from '../../core/http/api-error';

/**
 * Step 1 of first-run setup: which MySQL 8.4 database NestSlate uses. «Test» checks the connection and the version;
 * «Save» creates the tables (and the database, when an administrator account is given) and stores the settings, with
 * the password encrypted on the server. The administrator account is used once and never stored.
 */
@Component({
  selector: 'ns-database-step',
  imports: [FormsModule, TranslocoDirective],
  templateUrl: './database-step.html',
  styleUrl: './database-step.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DatabaseStep {
  private readonly api = inject(AuthApi);

  /** The setup code from the page, when the API requires one. */
  readonly code = input('');

  /** Emitted when the database is saved and setup can go on to the site administrator. */
  readonly saved = output<void>();

  /** The form model. Port 3306 is MySQL's default; a server that also runs 5.7 often has 8.4 on another port. */
  protected readonly model = signal({ host: 'localhost', port: 3306, database: 'nestslate', userName: 'nestslate', password: '' });

  /** Whether the administrator fields are shown. */
  protected readonly useAdmin = signal(false);

  /** The administrator account. */
  protected readonly admin = signal({ userName: 'root', password: '' });

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** The MySQL version after a successful test, or `null`. */
  protected readonly version = signal<string | null>(null);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** The version the server reported with `database.wrong_version`. */
  protected readonly foundVersion = signal<string | null>(null);

  /**
   * Updates one field of the connection model.
   * @param field The field.
   * @param value The new value.
   */
  protected set(field: 'host' | 'port' | 'database' | 'userName' | 'password', value: string | number): void {
    this.model.update((m) => ({ ...m, [field]: value }));
    this.version.set(null);
  }

  /** Tries the settings without saving. */
  protected test(): Promise<void> {
    return this.run(async () => this.version.set((await this.api.testDatabase(this.request())).version));
  }

  /** Prepares the database and saves the settings. */
  protected save(): Promise<void> {
    return this.run(async () => {
      await this.api.saveDatabase(this.request());
      this.saved.emit();
    });
  }

  private request(): DatabaseSetup {
    const admin = this.useAdmin() ? this.admin() : null;
    return {
      code: this.code(),
      ...this.model(),
      port: Number(this.model().port),
      adminUserName: admin?.userName.trim() || null,
      adminPassword: admin?.password ?? null,
    };
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    this.foundVersion.set(null);
    try {
      await action();
    } catch (e) {
      this.error.set(errorKey(e));
      if (e instanceof HttpErrorResponse) this.foundVersion.set((e.error as { version?: string } | null)?.version ?? null);
    } finally {
      this.busy.set(false);
    }
  }
}
