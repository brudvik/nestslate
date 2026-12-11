import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { MealsApi } from '../../core/family/meals-api';
import { PageHeader } from '../../shared/page-header';
import { FamilyContext } from './family-context';
import { isoDate, weekNumber, weekOf } from './week';

/** The longest dinner text; matches the server. */
export const MAX_MEAL_LENGTH = 100;

/**
 * The family's dinner plan, a week at a time: write what's for dinner each day, and the weekly menu widget shows it.
 * Every member may plan. A day saves when the field is left; clearing it clears the day.
 */
@Component({
  selector: 'ns-family-meals',
  imports: [TranslocoDirective, PageHeader],
  template: `
    <section class="ns-view" *transloco="let t">
      <ns-page-header [heading]="t('nav.meals')" [context]="context.name()" />
      <div class="ns-view-body">
        <section class="ns-panel week">
          <header class="ns-panel-head">
            <button class="ns-button ghost small" type="button" (click)="move(-7)" [attr.aria-label]="t('meals.previous')">‹</button>
            <h2>{{ t('meals.week', { n: number() }) }}</h2>
            <button class="ns-button ghost small" type="button" (click)="move(7)" [attr.aria-label]="t('meals.next')">›</button>
          </header>
          <div class="ns-panel-body">
            <ul>
              @for (d of days(); track d) {
                <li [class.today]="d === today">
                  <label [for]="'meal-' + d">{{ dayName(d) }}</label>
                  <input [id]="'meal-' + d" [maxLength]="max" [placeholder]="t('meals.placeholder')" [value]="meals()[d] ?? ''"
                    [disabled]="!loaded()" (change)="save(d, $any($event.target).value)" />
                </li>
              }
            </ul>
            <p class="ns-hint">{{ t('meals.hint') }}</p>
            @if (error(); as key) {
              <p class="ns-error" role="alert">{{ t(key) }}</p>
            }
          </div>
        </section>
      </div>
    </section>
  `,
  styles: `
    :host { display: contents; }
    .week { max-width: 640px; }
    .ns-panel-head { display: flex; align-items: center; gap: 12px; }
    .ns-panel-head h2 { flex: 1; text-align: center; }
    ul { list-style: none; margin: 0 0 12px; padding: 0; display: flex; flex-direction: column; gap: 8px; }
    li { display: grid; grid-template-columns: 9em 1fr; align-items: center; gap: 12px; }
    label { display: block; }
    label::first-letter { text-transform: uppercase; }
    li.today label { font-weight: 700; color: var(--ns-orange); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyMeals implements OnInit {
  private readonly api = inject(MealsApi);
  private readonly transloco = inject(TranslocoService);

  /** The family. */
  protected readonly context = inject(FamilyContext);

  /** The longest text. */
  protected readonly max = MAX_MEAL_LENGTH;

  /** Today, `yyyy-MM-dd`. */
  protected readonly today = isoDate(new Date());

  /** A day in the week shown. */
  private readonly anchor = signal(new Date());

  /** The week's days. */
  protected readonly days = computed(() => weekOf(this.anchor()));

  /** The week number. */
  protected readonly number = computed(() => weekNumber(this.days()[0]));

  /** Dinners by day. */
  protected readonly meals = signal<Record<string, string>>({});

  /** Whether the week is loaded. */
  protected readonly loaded = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads this week. */
  ngOnInit(): Promise<void> {
    return this.load();
  }

  /**
   * Shows another week.
   * @param days Days to move, ±7.
   */
  protected move(days: number): Promise<void> {
    const a = this.anchor();
    this.anchor.set(new Date(a.getFullYear(), a.getMonth(), a.getDate() + days));
    return this.load();
  }

  /**
   * Saves a day's dinner.
   * @param date The day.
   * @param text The dinner, or empty to clear.
   */
  protected async save(date: string, text: string): Promise<void> {
    this.error.set(null);
    try {
      await this.api.set(this.context.id(), date, text.trim());
      this.meals.update((m) => ({ ...m, [date]: text.trim() }));
    } catch (e) {
      this.error.set(errorKey(e));
    }
  }

  /**
   * The weekday and date, such as «mandag 15. des.».
   * @param date `yyyy-MM-dd`.
   * @returns The text.
   */
  protected dayName(date: string): string {
    const tag = this.transloco.getActiveLang() === 'en' ? 'en-GB' : 'nb-NO';
    return new Intl.DateTimeFormat(tag, { weekday: 'long', day: 'numeric', month: 'short', timeZone: 'UTC' }).format(new Date(`${date}T12:00:00Z`));
  }

  private async load(): Promise<void> {
    this.loaded.set(false);
    this.error.set(null);
    const days = this.days();
    try {
      const list = await this.api.list(this.context.id(), days[0], days[6]);
      this.meals.set(Object.fromEntries(list.map((m) => [m.date, m.text])));
      this.loaded.set(true);
    } catch (e) {
      this.error.set(errorKey(e));
    }
  }
}
