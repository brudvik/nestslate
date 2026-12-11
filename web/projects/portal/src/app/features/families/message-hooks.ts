import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { HooksApi, MessageHookView } from '../../core/family/hooks-api';
import { errorKey } from '../../core/http/api-error';
import { LocalDatePipe } from '../../shared/local-date.pipe';

/** The most webhooks a family has; matches the server. */
export const MAX_HOOKS = 10;

/**
 * Webhooks that post messages to the screens, for family administrators: Homey flows, Home Assistant automations or
 * any script call a secret address, and the message shows at once under the webhook's name. The address is shown
 * once, when made, like a password; a webhook that leaks is removed and made again.
 */
@Component({
  selector: 'ns-message-hooks',
  imports: [FormsModule, TranslocoDirective, LocalDatePipe],
  template: `
    <section class="ns-panel" *transloco="let t">
      <header class="ns-panel-head"><h2>{{ t('hooks.title') }}</h2></header>
      <div class="ns-panel-body ns-form">
        <p class="ns-hint">{{ t('hooks.hint') }}</p>
        @if (made(); as url) {
          <div class="made" role="status">
            <label for="hook-url">{{ t('hooks.madeLabel') }}</label>
            <input id="hook-url" readonly [value]="url" (focus)="$any($event.target).select()" />
            <p class="ns-hint">{{ t('hooks.madeHint') }}</p>
            <code>curl -X POST -H "Content-Type: text/plain" -d "{{ t('hooks.example') }}" "{{ url }}?minutes=30"</code>
          </div>
        }
        <ul class="ns-rows">
          @for (h of hooks(); track h.id) {
            <li>
              <span class="ns-row-text">
                <strong>{{ h.name }}</strong>
                <small>{{ h.lastUsedAtUtc ? t('hooks.lastUsed', { date: (h.lastUsedAtUtc | localDate: 'short') }) : t('hooks.neverUsed') }}</small>
              </span>
              <button class="ns-button ghost small" type="button" [disabled]="busy()" (click)="remove(h)">{{ t('hooks.remove') }}</button>
            </li>
          }
        </ul>
        @if (hooks().length < max) {
          <form class="add" (ngSubmit)="create()">
            <label for="hook-name">{{ t('hooks.name') }}</label>
            <div class="row">
              <input id="hook-name" name="name" required maxlength="40" [placeholder]="t('hooks.namePlaceholder')"
                [ngModel]="name()" (ngModelChange)="name.set($event)" />
              <button class="ns-button" type="submit" [disabled]="busy() || !name().trim()">{{ t('hooks.create') }}</button>
            </div>
          </form>
        }
        @if (error(); as key) {
          <p class="ns-error" role="alert">{{ t(key) }}</p>
        }
      </div>
    </section>
  `,
  styles: `
    .made { display: flex; flex-direction: column; gap: 6px; padding: 12px; border-radius: 10px; box-shadow: inset 0 0 0 1px var(--ns-line); }
    code { display: block; padding: 8px; border-radius: 8px; font-size: 12px; overflow-wrap: anywhere; background: color-mix(in srgb, var(--ns-navy) 60%, transparent); }
    .row { display: flex; gap: 8px; }
    .row input { flex: 1; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MessageHooks implements OnInit {
  private readonly api = inject(HooksApi);

  /** The family. */
  readonly familyId = input.required<string>();

  /** The most webhooks. */
  protected readonly max = MAX_HOOKS;

  /** The webhooks. */
  protected readonly hooks = signal<MessageHookView[]>([]);

  /** The address of the webhook just made, shown once. */
  protected readonly made = signal<string | null>(null);

  /** The name for a new webhook. */
  protected readonly name = signal('');

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads the webhooks. */
  ngOnInit(): Promise<void> {
    return this.run(() => this.load());
  }

  /** Makes a webhook and shows its address once. */
  protected create(): Promise<void> {
    return this.run(async () => {
      const { token } = await this.api.create(this.familyId(), this.name().trim());
      this.made.set(`${location.origin}/api/hooks/messages/${token}`);
      this.name.set('');
      await this.load();
    });
  }

  /**
   * Removes a webhook.
   * @param hook The webhook.
   */
  protected remove(hook: MessageHookView): Promise<void> {
    return this.run(async () => {
      await this.api.remove(this.familyId(), hook.id);
      this.made.set(null);
      await this.load();
    });
  }

  private async load(): Promise<void> {
    this.hooks.set(await this.api.list(this.familyId()));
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
