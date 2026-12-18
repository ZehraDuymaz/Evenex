import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { UiInput } from '../../../shared/components/ui-input/ui-input';
import { UiButton } from '../../../shared/components/ui-button/ui-button';
import { SelectOption, UiSelect } from '../../../shared/components/ui-select/ui-select';
import { EventService } from '../../../core/services/event.service';
import { VenueService } from '../../../core/services/venue.service';
import { VenueResponse } from '../../../core/models/api.models';
import { getErrorMessage } from '../../../core/utils/api-error';
import { toUtcIso } from '../../../core/date.config';

@Component({
  selector: 'app-create-event',
  standalone: true,
  imports: [CommonModule, RouterModule, ReactiveFormsModule, UiInput, UiButton, UiSelect],
  templateUrl: './create-event.html',
  styleUrl: './create-event.scss'
})
export class CreateEvent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly eventService = inject(EventService);
  private readonly venueService = inject(VenueService);
  private readonly router = inject(Router);

  readonly eventForm = this.fb.nonNullable.group({
    venueId: ['', Validators.required],
    title: ['', Validators.required],
    description: ['', Validators.required],
    date: ['', Validators.required],
    time: ['', Validators.required],
    // İsteğe bağlı; yazılırsa http(s) ile başlamalı (backend'de aynı kural: EventImageUrl)
    imageUrl: ['', [Validators.pattern(/^\s*https?:\/\/\S+\s*$/i), Validators.maxLength(500)]],
    // Fiyat backend'de etkinliğe değil EventSection'a (bölüme) ait; bilet satış tarihi ise henüz yok.
    // Backend desteklediğinde açılacak.
    price: [{ value: '', disabled: true }],
    ticketSaleStartDate: [{ value: '', disabled: true }]
  });

  readonly venues = signal<VenueResponse[]>([]);
  readonly isLoadingVenues = signal(true);
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal('');

  // Mekan listesini açılır listenin anlayacağı { value, label } şekline çeviriyoruz.
  // computed olduğu için venues değişince kendiliğinden yeniden hesaplanır.
  readonly venueOptions = computed<SelectOption[]>(() =>
    this.venues().map((venue) => ({ value: venue.id, label: `${venue.name} (${venue.address})` }))
  );

  ngOnInit(): void {
    // Etkinlik bir mekâna bağlı olmak zorunda; seçim yapılabilsin diye önce mekânları çekiyoruz
    this.venueService.getAll().subscribe({
      next: (venues) => {
        this.venues.set(venues);
        this.isLoadingVenues.set(false);
      },
      error: (error) => {
        this.errorMessage.set(getErrorMessage(error));
        this.isLoadingVenues.set(false);
      }
    });
  }

  onSubmit(): void {
    if (this.eventForm.invalid) {
      this.eventForm.markAllAsTouched();
      return;
    }

    const { venueId, title, description, date, time, imageUrl } = this.eventForm.getRawValue();

    // Tarih ("2026-12-12") ve saat ("20:00") ayrı alanlardan geliyor. toUtcIso bunları Türkiye saati
    // olarak yorumlayıp UTC'ye çevirir: "2026-12-12T17:00:00.000Z" (bkz. core/date.config.ts).
    const eventDateIso = toUtcIso(date, time);

    // Backend de kontrol ediyor ama boşuna istek atmamak için burada da bakıyoruz
    if (new Date(eventDateIso).getTime() < Date.now()) {
      this.errorMessage.set('Sadece gelecek tarihler için etkinlik oluşturulabilir.');
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');

    this.eventService
      .create({ venueId, title, description, eventDate: eventDateIso, imageUrl: imageUrl.trim() || null })
      .subscribe({
        next: () => this.router.navigate(['/admin/events']),
        error: (error) => {
          this.errorMessage.set(getErrorMessage(error));
          this.isSubmitting.set(false);
        }
      });
  }

  imageUrlError(): string {
    const control = this.eventForm.controls.imageUrl;
    return control.touched && control.invalid ? 'http:// veya https:// ile başlayan, en fazla 500 karakterlik bir adres girin.' : '';
  }

  fieldError(field: 'venueId' | 'title' | 'description' | 'date' | 'time'): string {
    const control = this.eventForm.controls[field];
    return control.touched && control.hasError('required') ? 'Bu alan zorunludur.' : '';
  }
}
