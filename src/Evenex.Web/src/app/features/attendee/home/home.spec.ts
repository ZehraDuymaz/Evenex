import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { Home } from './home';
import { API_URL } from '../../../core/api.config';

describe('Home', () => {
  let fixture: ComponentFixture<Home>;
  let html: HTMLElement;

  const event = (id: string, title: string, venueAddress: string, daysLater: number) => ({
    id, venueId: 'v', venueName: 'Mekan', venueAddress, minPrice: 300, title, description: '',
    eventDate: new Date(Date.now() + daysLater * 86_400_000).toISOString(), status: 'Published'
  });
  const titles = () => [...html.querySelectorAll('.event-title')].map((e) => e.textContent);

  async function load(events: unknown[]) {
    await TestBed.configureTestingModule({
      imports: [Home],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();
    fixture = TestBed.createComponent(Home);
    html = fixture.nativeElement;
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne(`${API_URL}/event`).flush(events);
    await fixture.whenStable();
  }

  it('gerçek etkinlikleri listeler', async () => {
    await load([event('1', 'Caz Gecesi', 'İzmir', 3), event('2', 'Tiyatro', 'Ankara', 20)]);
    expect(titles()).toEqual(['Caz Gecesi', 'Tiyatro']);
    expect(html.querySelector('.hero-title')?.textContent).toBe('Caz Gecesi');
  });

  it('arama Türkçe harfleri doğru eşleştirir, gün filtresi uzak etkinliği gizler', async () => {
    await load([event('1', 'Caz Gecesi', 'İzmir', 3), event('2', 'Tiyatro', 'Ankara', 20)]);

    fixture.componentInstance.searchText.set('izmir');
    await fixture.whenStable();
    expect(titles()).toEqual(['Caz Gecesi']);

    fixture.componentInstance.searchText.set('');
    fixture.componentInstance.dayLimit.set(7);
    await fixture.whenStable();
    expect(titles()).toEqual(['Caz Gecesi']);
  });

  it('öne çıkanlar sondan başa, baştan sona döner', async () => {
    await load([event('1', 'Bir', 'x', 1), event('2', 'İki', 'x', 2)]);
    const home = fixture.componentInstance;
    home.onUserSlide(-1);
    expect(home.heroEvent()?.title).toBe('İki');
    home.onUserSlide(1);
    expect(home.heroEvent()?.title).toBe('Bir');
  });

  it('etkinlik yoksa boş mesajı gösterir', async () => {
    await load([]);
    expect(html.textContent).toContain('Şu anda yaklaşan etkinlik yok');
  });
});
