import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { TasksData } from './family-data';

/**
 * The task widget: for each member, how far they have come and what is next («Emma 3/5 › Vacuum»), with tasks for
 * anyone as their own line. Ticking off happens in the portal; the screen shows who has done their part. Rows line up
 * in columns (a subgrid), so names, counts and bars are read at a glance. A one-row tile shows only the counts.
 * Stars earned this week (one per finished task given to someone) close each row, unless turned off in Studio.
 */
@Component({
  selector: 'nsw-tasks-widget',
  imports: [TranslocoPipe],
  template: `
    @let d = data();
    @if (d.people.length === 0) {
      <p class="empty">{{ 'widgets.noTasks' | transloco }}</p>
    } @else if (height() === 1) {
      <p class="line">
        @for (p of d.people; track $index) {
          <span class="chip" [class.finished]="p.done === p.total">{{ p.name ?? ('widgets.anyone' | transloco) }} <strong>{{ p.done }}/{{ p.total }}</strong>@if (showStars() && p.stars) { <span class="stars">★{{ p.stars }}</span> }</span>
        }
      </p>
    } @else {
      <ul>
        @for (p of d.people; track $index) {
          <li [class.finished]="p.done === p.total">
            <span class="who">{{ p.name ?? ('widgets.anyone' | transloco) }}</span>
            <span class="count">{{ p.done }}/{{ p.total }}</span>
            <span class="bar" aria-hidden="true"><span [style.width.%]="(p.done / p.total) * 100"></span></span>
            <span class="next">
              @if (p.next) { › {{ p.next }} } @else { {{ 'widgets.allDone' | transloco }} }
            </span>
            <span class="stars" [attr.aria-label]="p.stars ? ('widgets.stars' | transloco: { count: p.stars }) : null">
              @if (showStars() && p.stars) { ★ {{ p.stars }} }
            </span>
          </li>
        }
      </ul>
    }
  `,
  styles: `
    :host { display: block; height: 100%; overflow: hidden; container-type: size; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: auto auto minmax(3em, 6em) 1fr auto;
      column-gap: 0.7em; row-gap: 0.55em; align-items: center; }
    li { display: grid; grid-column: 1 / -1; grid-template-columns: subgrid; align-items: center; }
    .who { font-weight: 700; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; max-width: 9em; }
    .count { font-weight: 800; font-variant-numeric: tabular-nums; text-align: right; }
    .bar { height: 0.45em; border-radius: 1em; background: color-mix(in srgb, var(--ns-dark-text) 14%, transparent); overflow: hidden; }
    .bar span { display: block; height: 100%; border-radius: inherit; background: var(--ns-agenda); }
    .next { min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap;
      color: color-mix(in srgb, var(--ns-dark-text) 75%, transparent); }
    li.finished .bar span { background: var(--ns-waste); }
    li.finished .next { color: var(--ns-waste); font-weight: 700; }
    .line { margin: 0; height: 100%; display: flex; flex-wrap: wrap; align-content: center; gap: 0.3em 0.9em; }
    .chip { white-space: nowrap; }
    .chip.finished strong { color: var(--ns-waste); }
    .empty { margin: 0; opacity: 0.7; }
    .stars { color: var(--ns-weather); font-weight: 800; font-variant-numeric: tabular-nums; white-space: nowrap; }
    .chip .stars { margin-left: 0.3em; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TasksWidget {
  /** The list's progress. */
  readonly data = input.required<TasksData>();

  /** Tile height in rows: a one-row tile shows only the counts. */
  readonly height = input(2);

  /** Whether this week's stars are shown. */
  readonly showStars = input(true);
}
