import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export interface ClinicService {
  id: number;
  name: string;
  description: string;
  price: number;
  isStartingPrice: boolean;
}

export interface AppointmentInput {
  name: string;
  phone: string;
  email: string;
  message: string;
}

@Injectable({ providedIn: 'root' })
export class ClinicApi {
  private readonly http = inject(HttpClient);

  services() {
    return this.http.get<ClinicService[]>('/api/services');
  }

  requestAppointment(input: AppointmentInput) {
    return this.http.post<{ id: number }>('/api/appointments', input);
  }
}
