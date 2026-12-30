import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Role } from './auth';

interface UserSummary {
  id: number;
  username: string;
  role: Role;
}

/** Shown to administrators only. The API enforces the same rule. */
@Component({
  selector: 'app-users',
  imports: [ReactiveFormsModule],
  templateUrl: './users.html',
})
export class Users {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/admin/users';

  protected readonly users = signal<UserSummary[]>([]);
  protected readonly error = signal('');
  protected readonly form = inject(NonNullableFormBuilder).group({
    username: ['', [Validators.required, Validators.minLength(3), Validators.pattern(/^[A-Za-z0-9._\-]+$/)]],
    password: ['', [Validators.required, Validators.minLength(10)]],
    role: ['Staff' as Role],
  });

  constructor() {
    this.load();
  }

  protected add() {
    this.error.set('');
    if (this.form.invalid) {
      this.error.set('Use a username of 3+ letters or numbers and a password of 10+ characters.');
      return;
    }
    this.http.post(this.url, this.form.getRawValue()).subscribe({
      next: () => {
        this.form.reset();
        this.load();
      },
      error: (e) => this.fail(e),
    });
  }

  protected remove(user: UserSummary) {
    if (!confirm(`Delete the account "${user.username}"?`)) return;
    this.http.delete(`${this.url}/${user.id}`).subscribe({ next: () => this.load(), error: (e) => this.fail(e) });
  }

  private load() {
    this.http.get<UserSummary[]>(this.url).subscribe({ next: (u) => this.users.set(u), error: (e) => this.fail(e) });
  }

  private fail(e: HttpErrorResponse) {
    this.error.set(e.error?.detail ?? 'That did not work. Please try again.');
  }
}
