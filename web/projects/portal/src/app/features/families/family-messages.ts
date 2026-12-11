import { ChangeDetectionStrategy, Component, OnInit, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { FamilyMessageView, MAX_MESSAGE_LENGTH, MessagesApi } from '../../core/family/messages-api';
import { MessageHooks } from './message-hooks';
import { PageHeader } from '../../shared/page-header';
import { LocalDatePipe } from '../../shared/local-date.pipe';
import { FamilyContext } from './family-context';
import { MessageExpiry } from './message-expiry';

/**
 * The family's messages: short notes every member can post to the screens («Dinner at 5»), shown there newest first
 * until the author or an administrator removes them, or until the end chosen for them (then shown as passed for a
 * day).
 */
@Component({
  selector: 'ns-family-messages',
  imports: [LocalDatePipe, FormsModule, TranslocoDirective, PageHeader, MessageExpiry, MessageHooks],
  template: `
    <section class="ns-view" *transloco="let t">
      <ns-page-header [heading]="t('nav.messages')" [context]="context.name()" />
      <div class="ns-view-body">
        <div class="fill ns-split">
          <section class="ns-panel">
            <header class="ns-panel-head"><h2>{{ t('messages.title', { count: messages().length }) }}</h2></header>
            <div class="list">
              @if (loaded() && !messages().length) {
                <p class="ns-empty">{{ t('messages.none') }}</p>
              }
              <ul class="ns-rows">
                @for (m of messages(); track m.id) {
                  <li [class.passed]="isPassed(m)">
                    <span class="ns-row-text">
                      <strong>{{ m.text }}</strong>
                      <small>{{ m.authorName ?? t('messages.formerMember') }} · {{ m.postedAtUtc | localDate: 'short' }}</small>
                      @if (m.expiresAtUtc) {
                        <small>{{ isPassed(m) ? t('messages.passed') : t('messages.holdsUntil', { date: (m.expiresAtUtc | localDate: 'short') }) }}</small>
                      }
                    </span>
                    @if (m.canDelete) {
                      <button class="ns-button ghost small" type="button" [disabled]="busy()" (click)="remove(m)">{{ t('messages.delete') }}</button>
                    }
                  </li>
                }
              </ul>
            </div>
          </section>
          <div class="side">
          <section class="ns-panel">
            <header class="ns-panel-head"><h2>{{ t('messages.postTitle') }}</h2></header>
            <form class="ns-panel-body ns-form" (ngSubmit)="post()">
              <div>
                <label for="message-text">{{ t('messages.text') }}</label>
                <textarea id="message-text" name="text" rows="3" required [maxlength]="max" [placeholder]="t('messages.placeholder')"
                  [ngModel]="text()" (ngModelChange)="text.set($event)"></textarea>
              </div>
              <ns-message-expiry [(end)]="end" />
              <p class="ns-hint">{{ t('messages.hint', { left: max - text().length }) }}</p>
              <button class="ns-button" type="submit" [disabled]="busy() || !text().trim() || !expiry()?.valid()">{{ t('messages.post') }}</button>
              @if (error(); as key) {
                <p class="ns-error" role="alert">{{ t(key) }}</p>
              }
            </form>
          </section>
          @if (context.isAdmin()) {
            <ns-message-hooks [familyId]="context.id()" />
          }
          </div>
        </div>
      </div>
    </section>
  `,
  styles: `
    :host { display: contents; }
    .fill { height: 100%; }
    .list { flex: 1; min-height: 0; overflow-y: auto; }
    .ns-row-text strong { white-space: pre-line; overflow-wrap: anywhere; }
    textarea { resize: vertical; }
    li.passed .ns-row-text { opacity: 0.55; }
    li.passed strong { text-decoration: line-through; }
    form .ns-button { align-self: flex-start; }
    .side { display: flex; flex-direction: column; gap: 16px; min-height: 0; overflow-y: auto; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FamilyMessages implements OnInit {
  private readonly api = inject(MessagesApi);

  /** The family, read by the template. */
  protected readonly context = inject(FamilyContext);

  /** Longest message. */
  protected readonly max = MAX_MESSAGE_LENGTH;

  /** The messages. */
  protected readonly messages = signal<FamilyMessageView[]>([]);

  /** Whether the list has loaded once. */
  protected readonly loaded = signal(false);

  /** The message being written. */
  protected readonly text = signal('');

  /** When the new message ends, from the picker. */
  protected readonly end = signal<Date | null>(null);

  /** The end picker, to check and reset it. */
  protected readonly expiry = viewChild(MessageExpiry);

  /** Whether a request is running. */
  protected readonly busy = signal(false);

  /** Translation key of the last error, or `null`. */
  protected readonly error = signal<string | null>(null);

  /** Loads the messages. */
  ngOnInit(): Promise<void> {
    return this.run(() => this.load());
  }

  /** Posts the message and clears the form. */
  protected post(): Promise<void> {
    return this.run(async () => {
      await this.api.post(this.context.id(), this.text().trim(), this.end());
      this.text.set('');
      this.expiry()?.reset();
      await this.load();
    });
  }

  /**
   * Removes a message.
   * @param message The message.
   */
  protected remove(message: FamilyMessageView): Promise<void> {
    return this.run(async () => {
      await this.api.delete(this.context.id(), message.id);
      await this.load();
    });
  }

  /**
   * Whether a message has passed its end.
   * @param m The message.
   * @returns Whether it has.
   */
  protected isPassed(m: FamilyMessageView): boolean {
    return !!m.expiresAtUtc && Date.parse(m.expiresAtUtc) <= Date.now();
  }

  private async load(): Promise<void> {
    this.messages.set(await this.api.list(this.context.id()));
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
