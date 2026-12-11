import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** The icons the portal draws: simple 24 × 24 line paths, so they take the text colour (`currentColor`). */
const PATHS = {
  boards: 'M3 4h8v7H3zM13 4h8v4h-8zM13 10h8v10h-8zM3 13h8v7H3z',
  screens: 'M3 5h18v11H3zM8 20h8M12 16v4',
  sources: 'M4 6h16v14H4zM4 10h16M8 3v5M16 3v5',
  messages: 'M4 5h16v11H9l-5 4zM8 9h8M8 12h5',
  photos: 'M3 5h18v14H3zM3 16l5-5 4 4 3-3 6 6M15.5 9.5a1.5 1.5 0 1 0 .01 0',
  smartHome: 'M3 11l9-7 9 7M5 9.5V20h14V9.5M12 11.5a3 3 0 0 0-1.5 5.6V18h3v-.9a3 3 0 0 0-1.5-5.6z',
  lists: 'M9 6h11M9 12h11M9 18h11M4 6l1 1 2-2M4 12l1 1 2-2M4 18l1 1 2-2',
  occasions: 'M4 11h16v9H4zM3 8h18v3H3zM12 8v12M12 8c-1.5-3-5-3-5-1s3 1 5 1c2 0 5 1 5-1s-3.5-2-5 1',
  meals: 'M7 3v8M4.5 3v5a2.5 2.5 0 0 0 5 0V3M7 11v10M17 21V3c-2.5 1.5-3.5 4-3.5 8h3.5',
  members: 'M9 11a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7zM2.5 20c.8-3.4 3.4-5.5 6.5-5.5s5.7 2.1 6.5 5.5M16 4.3a3.5 3.5 0 0 1 0 6.4M18.5 14.8c1.5.9 2.6 2.7 3 5.2',
  plus: 'M12 5v14M5 12h14',
  connect: 'M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1',
  overview: 'M4 13a8 8 0 0 1 16 0M12 13l4-4M4 17h16',
  admins: 'M12 3l7 3v5c0 4.5-3 8.3-7 10-4-1.7-7-5.5-7-10V6zM9 12l2 2 4-4',
  mail: 'M3 6h18v12H3zM3 7l9 6 9-6',
  data: 'M4 6c0-1.7 3.6-3 8-3s8 1.3 8 3-3.6 3-8 3-8-1.3-8-3zM4 6v6c0 1.7 3.6 3 8 3s8-1.3 8-3V6M4 12v6c0 1.7 3.6 3 8 3s8-1.3 8-3v-6',
  account: 'M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM4 21c1-4 4.2-6 8-6s7 2 8 6',
  signOut: 'M15 4h4v16h-4M10 8l-4 4 4 4M6 12h10',
  back: 'M15 5l-7 7 7 7',
  trash: 'M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3',
  open: 'M14 4h6v6M20 4l-9 9M18 14v6H4V6h6',
  family: 'M3 11l9-7 9 7M5 10v10h14V10M10 20v-6h4v6',
} as const;

/** The name of an icon. */
export type IconName = keyof typeof PATHS;

/** A line icon, decorative by default (the text next to it says what it means). */
@Component({
  selector: 'ns-icon',
  template: `
    <svg viewBox="0 0 24 24" [attr.width]="size()" [attr.height]="size()" aria-hidden="true" focusable="false">
      <path [attr.d]="path()" />
    </svg>
  `,
  styles: `
    :host { display: inline-flex; flex: none; }
    svg { fill: none; stroke: currentColor; stroke-width: 1.8; stroke-linecap: round; stroke-linejoin: round; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Icon {
  /** Which icon. */
  readonly name = input.required<IconName>();

  /** Width and height in pixels. */
  readonly size = input(18);

  /** The path of the chosen icon. */
  protected readonly path = computed(() => PATHS[this.name()]);
}
