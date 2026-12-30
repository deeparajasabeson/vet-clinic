import { CurrencyPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { AppointmentForm } from './appointment-form';
import { ChatWidget } from './chat-widget';
import { ClinicApi, ClinicService } from './clinic-api';

@Component({
  selector: 'app-landing',
  imports: [AppointmentForm, ChatWidget, CurrencyPipe],
  templateUrl: './landing.html',
})
export class Landing {
  protected readonly phone = '+1-678.662.9052';
  protected readonly phoneLink = 'tel:+16786629052';
  protected readonly address = '1115 Promontory Drive, Marietta, GA 30062';
  protected readonly directions =
    'https://www.google.com/maps/dir/?api=1&destination=' + encodeURIComponent(this.address);
  protected readonly year = new Date().getFullYear();

  protected readonly menu = [
    { id: 'home', label: 'Home' },
    { id: 'about', label: 'About' },
    { id: 'services', label: 'Services & Prices' },
    { id: 'testimonials', label: 'Testimonials' },
    { id: 'location', label: 'Location' },
  ];
  protected readonly menuOpen = signal(false);

  // Sample testimonials with stock portraits: replace with real client reviews before launch.
  protected readonly testimonials = [
    {
      name: 'Sarah M.',
      pet: 'Mom to Biscuit',
      photo: 'https://randomuser.me/api/portraits/women/44.jpg',
      quote: 'They took the time to explain everything and treated our puppy like family. We would not go anywhere else.',
    },
    {
      name: 'David R.',
      pet: 'Dad to Luna',
      photo: 'https://randomuser.me/api/portraits/men/32.jpg',
      quote: 'Luna is usually terrified of the vet. The team was so gentle that she walked out wagging her tail.',
    },
    {
      name: 'Priya K.',
      pet: 'Mom to Mango',
      photo: 'https://randomuser.me/api/portraits/women/68.jpg',
      quote: 'Clear pricing, friendly staff and a spotless clinic. Mango’s dental cleaning went perfectly.',
    },
  ];

  protected readonly services = signal<ClinicService[]>([]);
  protected readonly servicesFailed = signal(false);

  constructor() {
    inject(ClinicApi)
      .services()
      .subscribe({
        next: (s) => this.services.set(s),
        error: () => this.servicesFailed.set(true),
      });
  }

  protected scrollTo(id: string, event: Event) {
    event.preventDefault();
    this.menuOpen.set(false);
    document.getElementById(id)?.scrollIntoView({ behavior: 'smooth' });
  }
}
