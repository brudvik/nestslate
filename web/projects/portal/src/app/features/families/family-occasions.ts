import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { Occasion, OccasionKind, OccasionsApi } from '../../core/family/occasions-api';
import { PageHeader } from '../../shared/page-header';
import { FamilyContext } from './family-context';

/**
 * The family's occasions: birthdays (day and month, the birth year if the age should show) and countdowns to one
 * date. Everyone sees them; administrators add and remove them. Day and month are chosen from lists, so the form
 * reads the same in every browser and language.
 */
@Component({
  selector: 'ns-family-occasions',
  imports: [FormsModule, TranslocoDirective, PageHeader],
  template: `
    <section class="ns-view" *transloco="let t">
      <ns-page-header [heading]="t('nav.occasions')" [context]="context.name()" />
      <div class="ns-view-body">
        <div class="fill" [class.ns-split]="context.isAdmin()">
          <section class="ns-panel">
            <header class="ns-panel-head"><h2>{{ t('occasions.title', { count: occasions().length }) }}</h2></header>
            <div class="list">
              @if (loaded() && !occasions().length) {
                <p class="ns-empty">{{ t(context.isAdmin() ? 'occasions.noneAdmin' : 'occasions.none') }}</p>
              }
              <ul class="ns-rows">
                @for (o of occasions(); track o.id) {
                  <li>
                    <span class="ns-row-text">
                      <strong>{{ o.kind === 'Birthday' ? '🎂' : '⏳' }} {{ o.name }}</strong>
                      <small>{{ t(o.kind === 'Birthday' ? 'occasions.birthday' : 'occasions.countdown') }} · {{ dateText(o) }}</small>
                    </span>
                    @if (context.isAdmin()) {
                      <button class="ns-button ghost small" type="button" [disabled]="busy()" (click)="remove(o)">{{ t('occasions.delete') }}</button>
                    }
                  </li>
                }
              </ul>
            </div>
          </section>
          @if (context.isAdmin()) {
            <section class="ns-panel">
              <header class="ns-panel-head"><h2>{{ t('occasions.addTitle') }}</h2></header>
              <form class="ns-panel-body ns-form" (ngSubmit)="add()">
                <div>
                  <label for="occasion-kind">{{ t('occasions.kind') }}</label>
                  <select id="occasion-kind" name="kind" [ngModel]="kind()" (ngModelChange)="kind.set($event)">
                    <option value="Birthday">{{ t('occasions.birthday') }}</option>
                    <option value="Countdown">{{ t('occasions.countdown') }}</option>
                  </select>
                </div>
                <div>
                  <label for="occasion-name">{{ t(kind() === 'Birthday' ? 'occasions.whose' : 'occasions.what') }}</label>
                  <input id="occasion-name" name="name" maxlength="80" required [ngModel]="name()" (ngModelChange)="name.set($event)"
                    [placeholder]="t(kind() === 'Birthday' ? 'occasions.whosePlaceholder' : 'occasions.whatPlaceholder')" />
                </div>
                <div class="date">
                  <div>
                    <label for="occasion-day">{{ t('occasions.day') }}</label>
                    <select id="occasion-day" name="day" [ngModel]="day()" (ngModelChange)="day.set(+$event)">
                      @for (d of days; track d) { <option [value]="d">{{ d }}</option> }
                    </select>
                  </div>
                  <div>
                    <label for="occasion-month">{{ t('occasions.month') }}</label>
                    <select id="occasion-month" name="month" [ngModel]="month()" (ngModelChange)="month.set(+$event)">
                      @for (m of months(); track m.value) { <option [value]="m.value">{{ m.name }}</option> }
                    </select>
                  </div>
                  <div>
                    <label for="occasion-year">{{ t(kind() === 'Birthday' ? 'occasions.bornYear' : 'occasions.year') }}</label>
                    <input id="occasion-year" name="year" inputmode="numeric" maxlength="4" [required]="kind() === 'Countdown'"
                      [ngModel]="year()" (ngModelChange)="year.set($event)" />
                  </div>
                </div>
                <p class="ns-hint">{{ t(kind() === 'Birthday' ? 'occasions.birthdayHint' : 'occasions.countdownHint') }}</p>
                <button class="ns-button" type="submit" [disabled]="busy() || !canAdd()">{{ t('occasions.add') }}</button>
                @if (error(); as key) {
                  <p class="ns-error" role="alert">{{ t(key) }}</p>
                }
              </form>
            </section>
          } @else if (error(); as key) {
            <p class="ns-error" role="alert">{{ t(key) }}</p>
          }
        </div>
      </div>
    </section>
  `,
  styles: `
    :host { display: contents; }
    .fill { height: 100%; }
    .fill:not(.ns-split) { display: flex; flex-direction: column; }
    .list { flex: 1; min-height: 0; overflow-y: auto; }
    .date { display: grid; grid-template-columns: 5rem 1fr 6rem; gap: 10px; }
    form .ns-button { align-self: flex-start; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyOccasions implements OnInit {
  private readonly api = inject(OccasionsApi);
  private readonly transloco = inject(TranslocoService);

  /** The family, read by the template. */
  protected readonly context = inject(FamilyContext);

  /** Days to choose from. */
  protected readonly days = Array.from({ length: 31 }, (_, i) => i + 1);

  /** Months to choose from, named in the portal's language. */
  protected readonly months = computed(() => {
    const format = new Intl.DateTimeFormat(this.locale(), { month: 'long', timeZone: 'UTC' });
    return Array.from({ length: 12 }, (_, i) => ({ value: i + 1, name: format.format(new Date(Date.UTC(2026, i, 1))) }));
  });

  /** The occasions. */
  protected readonly occasions = signal<Occasion[]>([]);

  /** Whether the list has loaded once. */
  protected readonly loaded = signal(false);

  /** Kind for a new occasion. */
  protected readonly kind = signal<OccasionKind>('Birthday');

  /** Name for a new occasion. */
  protected readonly name = signal('');

  /** Day for a new occasion. */
  protected readonly day = signal(1);

  /** Month for a new occasion. */
  protected readonly month = signal(1);

  /** Year for a new occasion, as typed. */
  protected readonly year = signal('');

  /** Whether the form can be sent: a name, and a four-digit year where one is needed or given. */
  protected readonly canAdd = computed(() => {
    const year = this.year().trim();
    return !!this.name().trim() && (year ? /^\d{4}$/.test(year) : this.kind() === 'Birthday');
  });

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  private readonly lang = signal(this.transloco.getActiveLang());
  private readonly locale = computed(() => (this.lang() === 'en' ? 'en-GB' : 'nb-NO'));

  constructor() {
    this.transloco.langChanges$.subscribe((l) => this.lang.set(l));
  }

  /** Loads the occasions. */
  ngOnInit(): Promise<void> {
    return this.run(() => this.load());
  }

  /**
   * An occasion's date as text: «13. desember 2016» or «13. desember» without a year.
   * @param o The occasion.
   * @returns The date.
   */
  protected dateText(o: Occasion): string {
    const options: Intl.DateTimeFormatOptions = o.year ? { day: 'numeric', month: 'long', year: 'numeric', timeZone: 'UTC' } : { day: 'numeric', month: 'long', timeZone: 'UTC' };
    return new Intl.DateTimeFormat(this.locale(), options).format(new Date(Date.UTC(o.year ?? 2024, o.month - 1, o.day)));
  }

  /** Adds the occasion and clears the name and year. */
  protected add(): Promise<void> {
    return this.run(async () => {
      const year = this.year().trim();
      await this.api.add(this.context.id(), { kind: this.kind(), name: this.name().trim(), month: this.month(), day: this.day(), year: year ? +year : null });
      this.name.set('');
      this.year.set('');
      await this.load();
    });
  }

  /**
   * Removes an occasion.
   * @param occasion The occasion.
   */
  protected remove(occasion: Occasion): Promise<void> {
    return this.run(async () => {
      await this.api.delete(this.context.id(), occasion.id);
      await this.load();
    });
  }

  private async load(): Promise<void> {
    this.occasions.set(await this.api.list(this.context.id()));
    this.loaded.set(true);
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
