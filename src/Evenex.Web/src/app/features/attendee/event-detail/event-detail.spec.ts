import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { EventDetail } from './event-detail';
import { API_URL } from '../../../core/api.config';

describe('EventDetail', () => {
  async function setup() {
    await TestBed.configureTestingModule({
      imports: [EventDetail],
      providers: [
        provideRouter([]), provideHttpClient(), provideHttpClientTesting(),
        // Sahte adres: /events/ev1
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: 'ev1' }) } } }
      ]
    }).compileComponents();
    const fixture = TestBed.createComponent(EventDetail);
    fixture.detectChanges();
    return { fixture, http: TestBed.inject(HttpTestingController), html: fixture.nativeElement as HTMLElement };
  }

  const event = {
    id: 'ev1', venueId: 'v1', venueName: 'Zorlu PSM', venueAddress: 'İstanbul', minPrice: 300,
    title: 'Konser', description: 'Açıklama', eventDate: '2099-01-01T17:00:00Z', status: 'Published'
  };
  const section = (id: string, name: string, basePrice: number, remainingCapacity: number) => ({
    id, eventId: 'ev1', sectionId: id, sectionName: name, sectionType: 'Seated', basePrice, capacity: 10, remainingCapacity
  });

  it('etkinliği ve bölümleri ucuzdan pahalıya gösterir', async () => {
    const { fixture, http, html } = await setup();
    http.expectOne(`${API_URL}/event/ev1`).flush(event);
    http.expectOne(`${API_URL}/eventsection/event/ev1`).flush([section('a', 'A Blok', 500, 10), section('b', 'B Blok', 300, 0)]);
    await fixture.whenStable();

    expect(html.textContent).toContain('Zorlu PSM');
    const names = [...html.querySelectorAll('.list-card-title')].map((e) => e.textContent);
    expect(names).toEqual(['B Blok', 'A Blok']);
    expect(html.textContent).toContain('Tükendi');
    expect(html.querySelector('.alert')).toBeNull();
  });

  it('iptal edilen etkinlikte uyarı gösterir', async () => {
    const { fixture, http, html } = await setup();
    http.expectOne(`${API_URL}/event/ev1`).flush({ ...event, status: 'Cancelled' });
    http.expectOne(`${API_URL}/eventsection/event/ev1`).flush([]);
    await fixture.whenStable();

    expect(html.textContent).toContain('Bu etkinlik iptal edildi.');
  });

  it('taslak/olmayan etkinlikte (404) backend mesajını gösterir', async () => {
    const { fixture, http, html } = await setup();
    const notFound = { status: 404, statusText: 'Not Found' };
    http.expectOne(`${API_URL}/eventsection/event/ev1`);
    http.expectOne(`${API_URL}/event/ev1`).flush({ detail: 'Etkinlik bulunamadı.' }, notFound);
    await fixture.whenStable();

    expect(html.textContent).toContain('Etkinlik bulunamadı.');
  });
});
