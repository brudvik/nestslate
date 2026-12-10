import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { SmartHomeApi, SmartHomeChoice } from '../../core/smart-home/smart-home-api';

/** The most entities one widget shows; matches the server. */
export const MAX_SMART_ENTITIES = 12;

/**
 * Chooses what a smart-home widget shows, from everything the family's Homey and Home Assistant offer, asked live.
 * The order of ticking is the order on the screen. A filter helps in a large home; chosen ones stay listed even when
 * the filter hides them, so they can be unticked.
 */
@Component({
  selector: 'ns-smart-home-picker',
  imports: [FormsModule, TranslocoDirective],
  template: `
    <fieldset class="picker" *transloco="let t">
      <legend>{{ t('studio.smartHome.title') }}</legend>
      @if (error(); as key) {
        <p class="error" role="alert">{{ t(key) }}</p>
      } @else if (loaded() && !choices().length) {
        <p class="hint">{{ t('studio.smartHome.none') }}</p>
      } @else if (choices().length > 8) {
        <input type="search" [placeholder]="t('studio.smartHome.filter')" [attr.aria-label]="t('studio.smartHome.filter')"
          [ngModel]="filter()" (ngModelChange)="filter.set($event)" />
      }
      <div class="rows">
        @for (c of shown(); track c.ref) {
          @let at = chosen().indexOf(c.ref);
          <label class="row">
            <input type="checkbox" [checked]="at >= 0" [disabled]="at < 0 && full()" (change)="toggle(c.ref)" />
            <span class="name">{{ c.name }}@if (c.zone) { <small> · {{ c.zone }}</small> }</span>
            @if (c.switchable) { <small class="tag">{{ t('studio.smartHome.switchable') }}</small> }
          </label>
        }
      </div>
      @if (choices().length) {
        <small class="hint">{{ t(full() ? 'studio.smartHome.full' : 'studio.smartHome.hint', { max: max }) }}</small>
      }
    </fieldset>
  `,
  styles: `
    .picker { display: flex; flex-direction: column; gap: 6px; width: 100%; margin: 0; padding: 0; border: 0; }
    legend { margin-bottom: 6px; font-size: 14px; font-weight: 600; }
    .rows { display: flex; flex-direction: column; gap: 2px; max-height: 320px; overflow-y: auto; }
    .row { display: flex; align-items: center; gap: 10px; min-height: 36px; margin: 0; font-size: 15px; font-weight: 500; cursor: pointer; }
    .row input { width: auto; min-height: 0; }
    .name { flex: 1; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .name small, .hint, .tag { font-size: 13px; color: var(--ns-muted); }
    .tag { flex: none; }
    .error { margin: 0; font-size: 14px; color: var(--ns-danger); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SmartHomePicker {
  private readonly api = inject(SmartHomeApi);

  /** The family. */
  readonly familyId = input.required<string>();

  /** The references chosen now, in order. */
  readonly chosen = input<readonly string[]>([]);

  /** Emitted with the new choice, in order. */
  readonly changed = output<string[]>();

  /** The most that can be chosen. */
  protected readonly max = MAX_SMART_ENTITIES;

  /** Everything offered. */
  protected readonly choices = signal<SmartHomeChoice[]>([]);

  /** Whether the choices have loaded. */
  protected readonly loaded = signal(false);

  /** Translation key of a failed load, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Text to filter by. */
  protected readonly filter = signal('');

  /** Whether no more can be chosen. */
  protected readonly full = computed(() => this.chosen().length >= MAX_SMART_ENTITIES);

  /** The choices the filter lets through, and every chosen one. */
  protected readonly shown = computed(() => {
    const q = this.filter().trim().toLocaleLowerCase();
    const chosen = new Set(this.chosen());
    return this.choices().filter((c) => !q || chosen.has(c.ref) || `${c.name} ${c.zone ?? ''}`.toLocaleLowerCase().includes(q));
  });

  constructor() {
    effect(() => void this.load(this.familyId()));
  }

  /**
   * Ticks or unticks a choice.
   * @param ref The entity.
   */
  protected toggle(ref: string): void {
    const now = [...this.chosen()];
    const at = now.indexOf(ref);
    if (at >= 0) now.splice(at, 1);
    else if (now.length < MAX_SMART_ENTITIES) now.push(ref);
    this.changed.emit(now);
  }

  private async load(familyId: string): Promise<void> {
    this.error.set(null);
    try {
      this.choices.set(await this.api.entities(familyId));
    } catch (e) {
      this.error.set(errorKey(e));
    } finally {
      this.loaded.set(true);
    }
  }
}
