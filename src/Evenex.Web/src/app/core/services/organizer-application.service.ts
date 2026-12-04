import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../api.config';
import {
  ApplicationStatus,
  CreateOrganizerApplicationRequest,
  OrganizerApplicationResponse
} from '../models/api.models';

/**
 * Backend'deki OrganizerApplicationController ile konuşan servis (api/organizerapplication).
 *   Kullanıcı: apply, getMine
 *   Admin:     getAll, approve, reject (başkası çağırırsa backend 403 döner)
 */
@Injectable({ providedIn: 'root' })
export class OrganizerApplicationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_URL}/organizerapplication`;

  apply(request: CreateOrganizerApplicationRequest): Observable<OrganizerApplicationResponse> {
    return this.http.post<OrganizerApplicationResponse>(this.baseUrl, request);
  }

  // Hiç başvuru yoksa backend 204 (boş cevap) döner; HttpClient bunu null olarak verir
  getMine(): Observable<OrganizerApplicationResponse | null> {
    return this.http.get<OrganizerApplicationResponse | null>(`${this.baseUrl}/mine`);
  }

  // status verilirse adrese ?status=Pending eklenir, verilmezse hepsi gelir
  getAll(status?: ApplicationStatus): Observable<OrganizerApplicationResponse[]> {
    const params = status ? new HttpParams().set('status', status) : undefined;
    return this.http.get<OrganizerApplicationResponse[]>(this.baseUrl, { params });
  }

  approve(id: string): Observable<OrganizerApplicationResponse> {
    return this.http.post<OrganizerApplicationResponse>(`${this.baseUrl}/${id}/approve`, null);
  }

  reject(id: string, note: string): Observable<OrganizerApplicationResponse> {
    return this.http.post<OrganizerApplicationResponse>(`${this.baseUrl}/${id}/reject`, { note });
  }
}
