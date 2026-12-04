import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { UiButton } from '../../../shared/components/ui-button/ui-button';
import { UiInput } from '../../../shared/components/ui-input/ui-input';
import { AuthService } from '../../../core/services/auth.service';
import { OrganizerApplicationService } from '../../../core/services/organizer-application.service';
import { OrganizerApplicationResponse } from '../../../core/models/api.models';
import { getErrorMessage } from '../../../core/utils/api-error';

/**
 * "Organizatör Ol" sayfası: /admin/apply
 *
 * Kullanıcının son başvurusuna göre 4 farklı görünüm:
 *   Hiç başvuru yok  -> başvuru formu
 *   Pending          -> "Başvurunuz inceleniyor"
 *   Rejected         -> red sebebi + yeniden başvuru formu
 *   Approved         -> yeni token alınır (rol Organizer olur) + "Tebrikler"
 */
@Component({
  selector: 'app-organizer-apply',
  imports: [RouterModule, ReactiveFormsModule, DatePipe, UiButton, UiInput],
  templateUrl: './organizer-apply.html',
  styleUrl: './organizer-apply.scss'
})
export class OrganizerApply implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly applicationService = inject(OrganizerApplicationService);
  readonly auth = inject(AuthService);

  readonly application = signal<OrganizerApplicationResponse | null>(null);
  readonly isLoading = signal(true);
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal('');

  readonly applyForm = this.fb.nonNullable.group({
    organizationName: ['', Validators.required],
    // Basit telefon kontrolü: rakam, boşluk, +, -, parantez; en az 10 karakter
    phoneNumber: ['', [Validators.required, Validators.pattern(/^[0-9+\-\s()]{10,}$/)]],
    description: ['', Validators.required]
  });

  ngOnInit(): void {
    // Zaten organizatör/admin ise başvuru sorgulamaya gerek yok, sayfa direkt "yetkiniz var" der
    if (this.auth.canManageEvents()) {
      this.isLoading.set(false);
      return;
    }

    this.applicationService.getMine().subscribe({
      next: (application) => {
        this.application.set(application);
        this.isLoading.set(false);

        if (application?.status === 'Rejected') {
          // Yeniden başvururken baştan yazmasın: eski bilgilerle formu doldur
          this.applyForm.patchValue(application);
        }

        // Admin onaylamış ama elimizdeki token hâlâ eski rolü ('User') taşıyor -> güncel token al.
        // Başarılı olunca auth.role() 'Organizer' olur, menü ve sayfa kendiliğinden güncellenir.
        if (application?.status === 'Approved') {
          this.auth.refresh().subscribe({ error: (error) => this.errorMessage.set(getErrorMessage(error)) });
        }
      },
      error: (error) => {
        this.errorMessage.set(getErrorMessage(error));
        this.isLoading.set(false);
      }
    });
  }

  submit(): void {
    if (this.applyForm.invalid) {
      this.applyForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');

    this.applicationService.apply(this.applyForm.getRawValue()).subscribe({
      next: (created) => {
        // Yeni başvuru Pending olarak geliyor; sayfa "inceleniyor" görünümüne geçer
        this.application.set(created);
        this.isSubmitting.set(false);
      },
      error: (error) => {
        this.errorMessage.set(getErrorMessage(error));
        this.isSubmitting.set(false);
      }
    });
  }

  fieldError(field: 'organizationName' | 'phoneNumber' | 'description'): string {
    const control = this.applyForm.controls[field];
    if (!control.touched || control.valid) return '';
    if (control.hasError('required')) return 'Bu alan zorunludur.';
    return 'Geçerli bir telefon numarası girin (örn. 0555 123 45 67).';
  }
}
