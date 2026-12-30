import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export const REQUEST_STATUSES = ['New', 'Contacted', 'Scheduled', 'Closed'] as const;
export type RequestStatus = (typeof REQUEST_STATUSES)[number];
export type NotificationStatus = 'Pending' | 'Sent' | 'Failed' | 'NotConfigured';

export interface AppointmentRequest {
  id: number;
  name: string;
  phone: string;
  email: string;
  message: string | null;
  createdAtUtc: string;
  status: RequestStatus;
  emailStatus: NotificationStatus;
  smsStatus: NotificationStatus;
}

export interface Inbox {
  emailConfigured: boolean;
  smsConfigured: boolean;
  requests: AppointmentRequest[];
}

@Injectable({ providedIn: 'root' })
export class AdminApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/admin';

  inbox() {
    return this.http.get<Inbox>(`${this.base}/appointments`);
  }

  setStatus(id: number, status: RequestStatus) {
    return this.http.put<void>(`${this.base}/appointments/${id}/status`, { status });
  }

  resend(id: number) {
    return this.http.post<void>(`${this.base}/appointments/${id}/resend`, {});
  }

  remove(id: number) {
    return this.http.delete<void>(`${this.base}/appointments/${id}`);
  }
}
