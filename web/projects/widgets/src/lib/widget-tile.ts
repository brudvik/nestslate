import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { WIDGET_ACCENT, WidgetKind } from './widget-kind';

/**
 * The frame every NestSlate widget is drawn in: a softly lit tile with a glow and a marker in the widget kind's accent
 * colour, and a small heading. Content is projected into a body that takes exactly the room left under the heading,
 * so a widget's footer (its data credit) stays inside the tile. Sizes scale with the container, so the same widget
 * works on a phone and a TV.
 */
@Component({
  selector: 'nsw-widget-tile',
  template: `
    <section class="tile" [style.--accent]="accent()">
      @if (heading()) {
        <h3>{{ heading() }}</h3>
      }
      <div class="body"><ng-content /></div>
    </section>
  `,
  styles: `
    :host { display: block; container-type: inline-size; }
    .tile { height: 100%; box-sizing: border-box; display: flex; flex-direction: column; padding: 0.95em 1.15em 0.85em;
      border-radius: var(--ns-radius, 14px); overflow: hidden; color: var(--ns-dark-text);
      background:
        radial-gradient(120% 80% at 0% 0%, color-mix(in srgb, var(--accent) 12%, transparent), transparent 60%),
        linear-gradient(180deg, color-mix(in srgb, var(--ns-navy) 82%, var(--ns-dark-background)),
          color-mix(in srgb, var(--ns-navy) 56%, var(--ns-dark-background)));
      box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--ns-dark-text) 7%, transparent),
        0 0.5em 1.4em color-mix(in srgb, var(--ns-dark-background) 55%, transparent); }
    h3 { flex: none; display: flex; align-items: center; gap: 0.55em; margin: 0 0 0.75em; font-size: 0.62em; font-weight: 800;
      letter-spacing: 0.12em; text-transform: uppercase; color: color-mix(in srgb, var(--ns-dark-text) 62%, transparent); }
    h3::before { content: ''; flex: none; width: 0.8em; height: 0.8em; border-radius: 0.28em; background: var(--accent);
      box-shadow: 0 0 0.9em color-mix(in srgb, var(--accent) 55%, transparent); }
    .body { flex: 1; min-height: 0; display: flex; flex-direction: column; }
    .body > :only-child { flex: 1; min-height: 0; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WidgetTile {
  /** Which kind of widget this is; decides the accent colour. */
  readonly kind = input.required<WidgetKind>();

  /** Small heading, already translated, for example «Vær». */
  readonly heading = input<string>('');

  /** The accent colour for {@link kind}. */
  protected readonly accent = computed(() => WIDGET_ACCENT[this.kind()]);
}
