import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { Header } from '../../../shared/components/header/header';
import { EventService } from '../../../core/services/event.service';
import { EventSectionService } from '../../../core/services/event-section.service';
import { EventResponse, EventSectionResponse } from '../../../core/models/api.models';
import { getErrorMessage } from '../../../core/utils/api-error';
import { SECTION_TYPE_LABELS } from '../../../core/labels';
import { isPast } from '../../../core/date.config';

/**
 * Herkese açık etkinlik sayfası: /events/{hash'li id}
 * Taslak etkinlikte backend, sahibi ve Admin dışındaki herkese 404 döner; burada ayrıca kontrol gerekmiyor.
 */
@Component({
  selector: 'app-event-detail',
  imports: [Header, RouterLink, DatePipe, CurrencyPipe],
  templateUrl: './event-detail.html',
  styleUrl: './event-detail.scss'
})
export class EventDetail implements OnInit {
  private readonly eventService = inject(EventService);
  private readonly eventSectionService = inject(EventSectionService);
  private readonly eventId = inject(ActivatedRoute).snapshot.paramMap.get('id')!;

  readonly event = signal<EventResponse | null>(null);
  readonly sections = signal<EventSectionResponse[]>([]);
  readonly isLoading = signal(true);
  readonly errorMessage = signal('');

  readonly sectionTypeLabels = SECTION_TYPE_LABELS;

  // Etkinliğin özel bir durumu varsa en üstte gösterilecek uyarı (normalde boş)
  readonly notice = computed(() => {
    const event = this.event();
    if (!event) return '';
    if (event.status === 'Cancelled') return 'Bu etkinlik iptal edildi.';
    if (isPast(event.eventDate)) return 'Bu etkinliğin tarihi geçti.';
    if (event.status === 'Draft') return 'Önizleme: bu etkinlik henüz taslak, sizden başka kimse göremez.';
    return '';
  });

  ngOnInit(): void {
    // İki istek aynı anda gider, ikisi de bitince sayfa çizilir
    forkJoin({
      event: this.eventService.getById(this.eventId),
      sections: this.eventSectionService.getByEvent(this.eventId)
    }).subscribe({
      next: ({ event, sections }) => {
        this.event.set(event);
        // En ucuz bölüm en üstte
        this.sections.set([...sections].sort((a, b) => a.basePrice - b.basePrice));
        this.isLoading.set(false);
      },
      error: (error) => {
        this.errorMessage.set(getErrorMessage(error));
        this.isLoading.set(false);
      }
    });
  }
}
