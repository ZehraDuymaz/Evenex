import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { EditEvent } from './edit-event';
import { API_URL } from '../../../core/api.config';

describe('EditEvent', () => {
  const event = {
    id: 'ev1', venueId: 'v1', venueName: 'Zorlu PSM', venueAddress: 'İstanbul', minPrice: 300, title: 'Konser',
    description: 'Açıklama', eventDate: '2099-01-01T17:00:00Z', imageUrl: 'https://site.com/a.jpg', status: 'Published'
  };

  async function load(response: object) {
    await TestBed.configureTestingModule({
      imports: [EditEvent],
      providers: [
        provideRouter([]), provideHttpClient(), provideHttpClientTesting(),
        // Sahte adres: /admin/events/ev1/edit
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: 'ev1' }) } } }
      ]
    }).compileComponents();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(EditEvent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne(`${API_URL}/event/ev1`).flush(response);
    await fixture.whenStable();
    return { page: fixture.componentInstance, html: fixture.nativeElement as HTMLElement, http, navigate, fixture };
  }

  it('hiçbir şey değiştirmeden kaydedince saat ve görsel aynı kalır', async () => {
    const { page, html, http, navigate } = await load(event);
    expect(page.eventForm.getRawValue()).toMatchObject({ date: '2099-01-01', time: '20:00' });

    html.querySelector('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne(`${API_URL}/event/ev1`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({
      title: 'Konser', description: 'Açıklama', eventDate: '2099-01-01T17:00:00.000Z', imageUrl: 'https://site.com/a.jpg'
    });
    request.flush(event);
    expect(navigate).toHaveBeenCalledWith(['/admin/events']);
  });

  it('görseli olmayan etkinlikte null geri gönderir', async () => {
    const { page, http } = await load({ ...event, imageUrl: null });
    page.onSubmit();
    expect(http.expectOne(`${API_URL}/event/ev1`).request.body.imageUrl).toBeNull();
  });

  it('geçmiş tarih seçilirse istek atmaz', async () => {
    const { page, http } = await load(event);
    page.eventForm.patchValue({ date: '2020-01-01' });
    page.onSubmit();
    http.expectNone(`${API_URL}/event/ev1`);
    expect(page.errorMessage()).toContain('geçmiş bir tarihe');
  });

  it('kayıt başarısız olursa backend mesajını gösterir ve sayfada kalır', async () => {
    const { page, html, http, navigate, fixture } = await load(event);
    page.onSubmit();
    http.expectOne(`${API_URL}/event/ev1`)
      .flush({ detail: 'Bu kayıt başka bir organizatöre ait.' }, { status: 403, statusText: 'Forbidden' });
    await fixture.whenStable();
    expect(html.textContent).toContain('Bu kayıt başka bir organizatöre ait.');
    expect(navigate).not.toHaveBeenCalled();
    expect(page.isSubmitting()).toBe(false);
  });

  it('iptal edilmiş etkinlikte form yerine açıklama gösterir', async () => {
    const { html } = await load({ ...event, status: 'Cancelled' });
    expect(html.querySelector('form')).toBeNull();
    expect(html.textContent).toContain('düzenlenemez');
  });
});
