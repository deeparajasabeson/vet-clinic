import { Component, ElementRef, OnDestroy, signal, viewChild } from '@angular/core';

interface ChatTurn {
  role: 'user' | 'assistant';
  content: string;
}

// The API accepts at most 20 turns; keeping 19 means the history always starts with a question.
const MAX_HISTORY = 19;

@Component({
  selector: 'app-chat-widget',
  templateUrl: './chat-widget.html',
})
export class ChatWidget implements OnDestroy {
  protected readonly open = signal(false);
  protected readonly turns = signal<ChatTurn[]>([]);
  protected readonly reply = signal('');
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly suggestions = [
    'How much is a wellness exam?',
    'Where are you located?',
    'How do I book a visit?',
  ];

  private readonly log = viewChild<ElementRef<HTMLElement>>('log');
  private readonly input = viewChild<ElementRef<HTMLInputElement>>('question');
  private abort?: AbortController;

  ngOnDestroy() {
    this.abort?.abort();
  }

  protected toggle() {
    this.open.update((v) => !v);
    if (this.open()) setTimeout(() => this.input()?.nativeElement.focus());
  }

  protected submit(event: Event) {
    event.preventDefault();
    const box = this.input()!.nativeElement;
    if (this.busy() || !box.value.trim()) return;
    const question = box.value.trim();
    box.value = '';
    void this.ask(question);
  }

  protected async ask(question: string) {
    if (this.busy()) return;
    const history: ChatTurn[] = [...this.turns(), { role: 'user', content: question }];
    this.turns.set(history);
    this.busy.set(true);
    this.error.set('');
    this.abort = new AbortController();
    this.scrollDown();

    try {
      // fetch rather than HttpClient, so the reply can be shown while it is still arriving.
      const response = await fetch('/api/chat', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ messages: history.slice(-MAX_HISTORY) }),
        signal: this.abort.signal,
      });
      if (!response.ok || !response.body) throw new Error(String(response.status));

      const reader = response.body.pipeThrough(new TextDecoderStream()).getReader();
      for (let part = await reader.read(); !part.done; part = await reader.read()) {
        this.reply.update((text) => text + part.value);
        this.scrollDown();
      }
      if (!this.reply()) throw new Error('empty');
      this.turns.update((t) => [...t, { role: 'assistant', content: this.reply().slice(0, 4000) }]);
    } catch (e) {
      // Drop the unanswered question so the history keeps alternating.
      this.turns.update((t) => t.slice(0, -1));
      this.error.set(
        (e as Error).message === '429'
          ? 'The assistant is busy. Please try again shortly, or call +1-678.662.9052.'
          : 'The assistant is unavailable right now. Please call +1-678.662.9052.',
      );
      const box = this.input()?.nativeElement;
      if (box) box.value = question;
    } finally {
      this.reply.set('');
      this.busy.set(false);
      this.scrollDown();
    }
  }

  private scrollDown() {
    setTimeout(() => {
      const el = this.log()?.nativeElement;
      if (el) el.scrollTop = el.scrollHeight;
    });
  }
}
