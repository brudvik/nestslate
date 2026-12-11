import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { MAX_TIMER_PRESETS, TIMER_PRESETS, timerPresets } from 'widgets';

/**
 * The kitchen timer's settings in Studio: a name shown above it (such as «Egg») and which quick-start buttons it has,
 * up to six. Emits each change as one setting, which the inspector stores on the widget.
 */
@Component({
  selector: 'ns-timer-settings',
  imports: [FormsModule, TranslocoDirective],
  template: `
    <ng-container *transloco="let t">
      <label for="timer-label">{{ t('studio.timer.label') }}</label>
      <input id="timer-label" maxlength="40" [placeholder]="t('studio.timer.labelPlaceholder')"
        [ngModel]="label()" (ngModelChange)="changed.emit({ key: 'label', value: $event })" />
      <fieldset>
        <legend>{{ t('studio.timer.presets', { max: max }) }}</legend>
        <div class="grid">
          @for (m of all; track m) {
            <label class="check">
              <input type="checkbox" [checked]="chosen().includes(m)" [disabled]="!chosen().includes(m) && chosen().length >= max"
                (change)="toggle(m, $any($event.target).checked)" />
              {{ t('studio.timer.minutes', { n: m }) }}
            </label>
          }
        </div>
      </fieldset>
    </ng-container>
  `,
  styles: `
    :host { display: contents; }
    fieldset { border: 0; padding: 0; margin: 0; display: flex; flex-direction: column; gap: 6px; }
    legend { padding: 0; margin-bottom: 6px; font-weight: 600; }
    .grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 6px 8px; }
    .check { display: flex; align-items: center; gap: 6px; font-weight: 400; font-size: 14px; }
    .check input { width: auto; margin: 0; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TimerSettings {
  /** The widget's settings. */
  readonly settings = input<Record<string, unknown>>({});

  /** A setting changed. */
  readonly changed = output<{ key: string; value: unknown }>();

  /** The minutes Studio offers. */
  protected readonly all = TIMER_PRESETS;

  /** The most buttons. */
  protected readonly max = MAX_TIMER_PRESETS;

  /** The chosen minutes. */
  protected readonly chosen = computed(() => timerPresets(this.settings()['presets']));

  /** The name shown above the timer. */
  protected readonly label = computed(() => {
    const value = this.settings()['label'];
    return typeof value === 'string' ? value : '';
  });

  /**
   * Adds or removes a preset, keeping them in order; the last one cannot be removed.
   * @param minutes The preset.
   * @param on Whether it is chosen.
   */
  protected toggle(minutes: number, on: boolean): void {
    const next = on ? [...this.chosen(), minutes] : this.chosen().filter((m) => m !== minutes);
    if (next.length) this.changed.emit({ key: 'presets', value: [...new Set(next)].sort((a, b) => a - b) });
  }
}
