import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { AdminApi, AppointmentRequest, Inbox, REQUEST_STATUSES, RequestStatus } from './admin-api';
import { Auth } from './auth';
import { Users } from './users';

@Component({
  selector: 'app-admin',
  imports: [DatePipe, Users],
  templateUrl: './admin.html',
})
export class Admin {
  private readonly api = inject(AdminApi);
  protected readonly auth = inject(Auth);

  protected readonly statuses = REQUEST_STATUSES;
  protected readonly view = signal<'loading' | 'login' | 'inbox'>('loading');
  protected readonly inbox = signal<Inbox | null>(null);
  protected readonly filter = signal<RequestStatus | 'All'>('All');
  protected readonly error = signal('');

  protected readonly visible = computed(() => {
    const all = this.inbox()?.requests ?? [];
    const filter = this.filter();
    return filter === 'All' ? all : all.filter((r) => r.status === filter);
  });

  constructor() {
    // Resumes the session after a reload, if the refresh cookie is still valid.
    this.auth.refresh().subscribe({ next: () => this.load(), error: () => this.view.set('login') });
    // Keeps new requests and delivery results current while the screen is open.
    const timer = setInterval(() => this.view() === 'inbox' && this.load(), 15_000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  protected count(status: RequestStatus) {
    return this.inbox()?.requests.filter((r) => r.status === status).length ?? 0;
  }

  protected login(event: Event, username: HTMLInputElement, password: HTMLInputElement) {
    event.preventDefault();
    this.error.set('');
    this.auth.login(username.value.trim(), password.value).subscribe({
      next: () => {
        password.value = '';
        this.load();
      },
      error: (e: HttpErrorResponse) =>
        this.error.set(
          e.status === 401 ? 'Wrong username or password.'
          : e.status === 429 ? 'Too many attempts. Wait a minute and try again.'
          : 'Could not reach the server.',
        ),
    });
  }

  protected logout() {
    this.auth.logout().subscribe({
      next: () => this.signedOut(),
      error: (e) => this.fail(e),
    });
  }

  protected setStatus(request: AppointmentRequest, value: string) {
    this.api.setStatus(request.id, value as RequestStatus).subscribe({
      next: () => this.load(),
      error: (e) => this.fail(e),
    });
  }

  protected resend(request: AppointmentRequest) {
    this.api.resend(request.id).subscribe({ next: () => this.load(), error: (e) => this.fail(e) });
  }

  protected remove(request: AppointmentRequest) {
    if (!confirm(`Permanently delete the request from ${request.name}?`)) return;
    this.api.remove(request.id).subscribe({ next: () => this.load(), error: (e) => this.fail(e) });
  }

  protected canResend(r: AppointmentRequest) {
    return [r.emailStatus, r.smsStatus].some((s) => s === 'Failed' || s === 'NotConfigured');
  }

  private load() {
    this.api.inbox().subscribe({
      next: (inbox) => {
        this.inbox.set(inbox);
        this.view.set('inbox');
        this.error.set('');
      },
      error: (e) => this.fail(e),
    });
  }

  private fail(e: HttpErrorResponse) {
    if (e.status === 401) return this.signedOut();
    if (this.view() === 'loading') this.view.set('login');
    this.error.set('Could not reach the server.');
  }

  private signedOut() {
    this.inbox.set(null);
    this.view.set('login');
  }
}
