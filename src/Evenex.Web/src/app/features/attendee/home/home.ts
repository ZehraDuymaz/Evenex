import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Header } from '../../../shared/components/header/header';
import { EventService } from '../../../core/services/event.service';
import { EventResponse } from '../../../core/models/api.models';
import { getErrorMessage } from '../../../core/utils/api-error';

const HERO_COUNT = 5;
const SLIDE_MS = 5000;
const DAY_MS = 24 * 60 * 60 * 1000;

/** Herkese açık ana sayfa: yayındaki ve yaklaşan etkinlikler. Hangilerinin görüneceğine backend karar veriyor. */
@Component({
  selector: 'app-home',
  imports: [RouterLink, Header, DatePipe, CurrencyPipe],
  templateUrl: './home.html',
  styleUrl: './home.scss'
})
export class Home implements OnInit, OnDestroy {
  private readonly eventService = inject(EventService);

  readonly events = signal<EventResponse[]>([]);
  readonly isLoading = signal(true);
  readonly errorMessage = signal('');

  readonly searchText = signal('');
  /** Kaç gün içindeki etkinlikler gösterilsin? 0 = sınır yok */
  readonly dayLimit = signal(0);

  // computed: arama metni, gün sınırı veya liste değişince kendiliğinden yeniden hesaplanır
  readonly filteredEvents = computed(() => {
    // toLocaleLowerCase('tr'): Türkçe'de "I" -> "ı", "İ" -> "i". Düz toLowerCase() bunu yanlış yapar.
    const search = this.searchText().trim().toLocaleLowerCase('tr');
    const limit = this.dayLimit();
    const latest = Date.now() + limit * DAY_MS;

    return this.events().filter((event) => {
      const text = `${event.title} ${event.venueName} ${event.venueAddress}`.toLocaleLowerCase('tr');
      return text.includes(search) && (limit === 0 || new Date(event.eventDate).getTime() <= latest);
    });
  });

  // Backend listeyi en yakın tarihten başlayarak verdiği için ilk 5 = en yakın 5 etkinlik
  readonly heroEvents = computed(() => this.events().slice(0, HERO_COUNT));
  private readonly heroIndex = signal(0);
  readonly heroEvent = computed<EventResponse | undefined>(() => this.heroEvents()[this.heroIndex()]);

  private slideTimer?: ReturnType<typeof setInterval>;

  ngOnInit(): void {
    this.eventService.getPublic().subscribe({
      next: (events) => {
        this.events.set(events);
        this.isLoading.set(false);
        this.startAutoSlide();
      },
      error: (error) => {
        this.errorMessage.set(getErrorMessage(error));
        this.isLoading.set(false);
      }
    });
  }

  // Sayfadan çıkılınca zamanlayıcıyı durdur, yoksa arka planda çalışmaya devam eder
  ngOnDestroy(): void {
    clearInterval(this.slideTimer);
  }

  onUserSlide(step: 1 | -1): void {
    this.slide(step);
    this.startAutoSlide(); // kullanıcı bastıysa süreyi baştan say
  }

  private startAutoSlide(): void {
    clearInterval(this.slideTimer);
    if (this.heroEvents().length > 1) {
      this.slideTimer = setInterval(() => this.slide(1), SLIDE_MS);
    }
  }

  // % (mod): sondan sonra başa döner. "+ count" ise baştan geri gidince eksiye düşmesin diye.
  private slide(step: number): void {
    const count = this.heroEvents().length;
    this.heroIndex.update((index) => (index + step + count) % count);
  }
}
