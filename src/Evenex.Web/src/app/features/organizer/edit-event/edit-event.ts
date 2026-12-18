import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { UiInput } from '../../../shared/components/ui-input/ui-input';
import { UiButton } from '../../../shared/components/ui-button/ui-button';
import { EventService } from '../../../core/services/event.service';
import { EventResponse } from '../../../core/models/api.models';
import { getErrorMessage } from '../../../core/utils/api-error';
import { fromUtcIso, isPast, toUtcIso } from '../../../core/date.config';

/**
 * Etkinlik düzenleme sayfası: /admin/events/{hash'li id}/edit
 * Oluşturma sayfasından iki farkı var:
 *  1. Önce etkinliği API'den çekip formu dolduruyor.
 *  2. POST (create) yerine PUT (update) gönderiyor.
 * Mekân değiştirilemez (UpdateEventDto'da VenueId yok), o yüzden sadece yazı olarak gösteriliyor.
 */
@Component({
  selector: 'app-edit-event',
  imports: [RouterModule, ReactiveFormsModule, UiInput, UiButton],
  templateUrl: './edit-event.html',
  // Görünüm oluşturma sayfasıyla aynı; stilleri kopyalamak yerine aynı dosyayı kullanıyoruz
  styleUrl: '../create-event/create-event.scss'
})
export class EditEvent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly eventService = inject(EventService);
  private readonly router = inject(Router);

  // Adresteki :id kısmı
  private readonly eventId = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';

  readonly eventForm = this.fb.nonNullable.group({
    title: ['', Validators.required],
    description: ['', Validators.required],
    date: ['', Validators.required],
    time: ['', Validators.required],
    // İsteğe bağlı; yazılırsa http(s) ile başlamalı (backend'de aynı kural: EventImageUrl)
    imageUrl: ['', [Validators.pattern(/^\s*https?:\/\/\S+\s*$/i), Validators.maxLength(500)]]
  });

  readonly event = signal<EventResponse | null>(null);
  readonly isLoading = signal(true);
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal('');

  // İptal edilmiş veya tarihi geçmiş etkinlik düzenlenemez; form yerine açıklama gösteriyoruz
  readonly isEditable = computed(() => {
    const event = this.event();
    return event !== null && event.status !== 'Cancelled' && !isPast(event.eventDate);
  });

  ngOnInit(): void {
    this.eventService.getById(this.eventId).subscribe({
      next: (event) => {
        this.event.set(event);
        // patchValue: formdaki alanları gelen bilgilerle doldurur
        this.eventForm.patchValue({
          title: event.title,
          description: event.description,
          imageUrl: event.imageUrl ?? '', // null gelebilir, form alanı ise metin bekliyor
          ...fromUtcIso(event.eventDate) // date ve time alanları (Türkiye saati)
        });
        this.isLoading.set(false);
      },
      error: (error) => {
        this.errorMessage.set(getErrorMessage(error));
        this.isLoading.set(false);
      }
    });
  }

  onSubmit(): void {
    if (this.eventForm.invalid) {
      this.eventForm.markAllAsTouched();
      return;
    }

    const { title, description, date, time, imageUrl } = this.eventForm.getRawValue();
    const eventDate = toUtcIso(date, time);

    // Backend de kontrol ediyor ama boşuna istek atmamak için burada da bakıyoruz
    if (isPast(eventDate)) {
      this.errorMessage.set('Etkinlik tarihi geçmiş bir tarihe alınamaz.');
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');

    // PUT tüm alanları değiştirir: imageUrl gönderilmezse etkinliğin görseli silinirdi
    this.eventService
      .update(this.eventId, { title, description, eventDate, imageUrl: imageUrl.trim() || null })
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

  fieldError(field: 'title' | 'description' | 'date' | 'time'): string {
    const control = this.eventForm.controls[field];
    return control.touched && control.hasError('required') ? 'Bu alan zorunludur.' : '';
  }
}
