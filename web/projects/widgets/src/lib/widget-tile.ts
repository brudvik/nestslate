import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { WIDGET_ACCENT, WidgetKind } from './widget-kind';

/**
 * The frame every NestSlate widget is drawn in: a tile with the widget kind's accent colour along the top edge and a
 * small heading. Content is projected. Sizes scale with the container, so the same widget works on a phone and a TV.
 */
@Component({
  selector: 'nsw-widget-tile',
  template: `
    <section class="tile" [style.--accent]="accent()">
      @if (heading()) {
        <h3>{{ heading() }}</h3>
      }
      <ng-content />
    </section>
  `,
  styles: `
    :host { display: block; container-type: inline-size; }
    .tile { height: 100%; padding: 1em 1.2em; border-radius: var(--ns-radius, 14px); border-top: 0.3em solid var(--accent);
      background: color-mix(in srgb, var(--ns-navy) 75%, var(--ns-dark-background)); color: var(--ns-dark-text); }
    h3 { margin: 0 0 0.6em; font-size: 0.85em; font-weight: 700; color: color-mix(in srgb, var(--ns-dark-text) 70%, transparent); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WidgetTile {
  /** Which kind of widget this is; decides the accent colour. */
  readonly kind = input.required<WidgetKind>();

  /** Small heading, already translated, for example «Vær · Yr». */
  readonly heading = input<string>('');

  /** The accent colour for {@link kind}. */
  protected readonly accent = computed(() => WIDGET_ACCENT[this.kind()]);
}
