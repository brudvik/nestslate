import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * The top of a working view: what this is (title, with the context above it) on the left and its actions on the
 * right, projected as content. Every view in the shell starts with one, so titles and buttons line up everywhere.
 */
@Component({
  selector: 'ns-page-header',
  template: `
    <header class="head">
      <div class="titles">
        @if (context(); as c) { <span class="context">{{ c }}</span> }
        <h1>{{ heading() }}</h1>
      </div>
      <div class="actions"><ng-content /></div>
    </header>
  `,
  styles: `
    .head { display: flex; align-items: center; justify-content: space-between; gap: 16px; min-height: 68px;
      padding: 12px 24px; border-bottom: 1px solid var(--ns-line); }
    .titles { display: flex; flex-direction: column; min-width: 0; }
    .context { font-size: 13px; font-weight: 600; color: var(--ns-muted); }
    h1 { font-size: 22px; font-weight: 800; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .actions { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; justify-content: flex-end; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PageHeader {
  /** The view's title. */
  readonly heading = input.required<string>();

  /** Where the view belongs (for example the family's name), shown small above the title. */
  readonly context = input<string | null>(null);
}
