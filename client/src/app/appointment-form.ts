import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ClinicApi } from './clinic-api';

@Component({
  selector: 'app-appointment-form',
  imports: [ReactiveFormsModule],
  templateUrl: './appointment-form.html',
})
export class AppointmentForm {
  private readonly api = inject(ClinicApi);

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    phone: ['', [Validators.required, Validators.maxLength(30), Validators.pattern(/^\+?[0-9\s().\-]{7,}$/)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(200)]],
    message: ['', [Validators.maxLength(1000)]],
  });

  protected readonly status = signal<'idle' | 'sending' | 'sent'>('idle');
  protected readonly error = signal('');

  protected invalid(field: 'name' | 'phone' | 'email') {
    const control = this.form.controls[field];
    return control.invalid && control.touched;
  }

  protected send() {
    this.error.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.status.set('sending');
    this.api.requestAppointment(this.form.getRawValue()).subscribe({
      next: () => {
        this.form.reset();
        this.status.set('sent');
      },
      error: (e: HttpErrorResponse) => {
        this.status.set('idle');
        this.error.set(
          e.status === 429
            ? 'Too many requests. Please wait a minute or call us.'
            : 'We could not send your request. Please call us at +1-678.662.9052.',
        );
      },
    });
  }

  protected again() {
    this.status.set('idle');
  }
}
