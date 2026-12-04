import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Observable } from 'rxjs';
import { OrganizerApplicationService } from '../../../core/services/organizer-application.service';
import { ApplicationStatus, OrganizerApplicationResponse } from '../../../core/models/api.models';
import { APPLICATION_STATUS_LABELS } from '../../../core/labels';
import { getErrorMessage } from '../../../core/utils/api-error';

// Filtre sekmeleri. value undefined = filtre yok (hepsi).
interface StatusFilter {
  value: ApplicationStatus | undefined;
  label: string;
}

/**
 * Admin'in başvuruları incelediği sayfa: /admin/applications
 * Bekleyen başvuruları onaylar ya da sebep yazarak reddeder.
 * Sadece Admin girebilir (roleGuard); backend de Admin olmayana 403 döner.
 */
@Component({
  selector: 'app-applications',
  imports: [DatePipe],
  templateUrl: './applications.html',
  styleUrl: './applications.scss'
})
export class Applications implements OnInit {
  private readonly applicationService = inject(OrganizerApplicationService);

  readonly filters: StatusFilter[] = [
    { value: 'Pending', label: 'Bekleyenler' },
    { value: 'Approved', label: 'Onaylananlar' },
    { value: 'Rejected', label: 'Reddedilenler' },
    { value: undefined, label: 'Tümü' }
  ];

  // Sayfa açılınca Admin'in asıl işi olan bekleyen başvurular görünsün
  readonly activeFilter = signal<ApplicationStatus | undefined>('Pending');
  readonly applications = signal<OrganizerApplicationResponse[]>([]);
  readonly isLoading = signal(true);
  readonly errorMessage = signal('');
  /** İsteği süren başvuru (Onayla/Reddet butonlarını kilitlemek için) */
  readonly busyId = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
  }

  selectFilter(value: ApplicationStatus | undefined): void {
    this.activeFilter.set(value);
    this.load();
  }

  load(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');
    this.applicationService.getAll(this.activeFilter()).subscribe({
      next: (applications) => {
        this.applications.set(applications);
        this.isLoading.set(false);
      },
      error: (error) => {
        this.errorMessage.set(getErrorMessage(error));
        this.isLoading.set(false);
      }
    });
  }

  statusLabel(status: ApplicationStatus): string {
    return APPLICATION_STATUS_LABELS[status];
  }

  approve(application: OrganizerApplicationResponse): void {
    if (!confirm(`${application.userEmail} (${application.organizationName}) organizatör olarak onaylansın mı?`)) return;
    this.decide(application, this.applicationService.approve(application.id));
  }

  reject(application: OrganizerApplicationResponse): void {
    // prompt: tarayıcının basit metin kutusu. İptal'e basılırsa null döner.
    const note = prompt('Red sebebi (kullanıcı bunu görecek):');
    if (note === null) return;
    if (!note.trim()) {
      this.errorMessage.set('Red sebebi zorunludur.');
      return;
    }
    this.decide(application, this.applicationService.reject(application.id, note.trim()));
  }

  // Onay ve red aynı adımları izliyor: isteği gönder, sonucu listeye yansıt
  private decide(application: OrganizerApplicationResponse, request: Observable<OrganizerApplicationResponse>): void {
    this.busyId.set(application.id);
    this.errorMessage.set('');
    request.subscribe({
      next: (updated) => {
        // "Bekleyenler" sekmesindeysek sonuçlanan başvuru listeden çıkar; diğer sekmelerde güncellenir
        this.applications.update((list) =>
          this.activeFilter() === 'Pending'
            ? list.filter((a) => a.id !== updated.id)
            : list.map((a) => (a.id === updated.id ? updated : a))
        );
        this.busyId.set(null);
      },
      error: (error) => {
        this.errorMessage.set(getErrorMessage(error));
        this.busyId.set(null);
      }
    });
  }
}
