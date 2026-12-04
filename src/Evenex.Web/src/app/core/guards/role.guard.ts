import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { UserRole } from '../models/api.models';
import { AuthService } from '../services/auth.service';

/**
 * Rol kontrolü yapan guard üretir. Backend'deki [Authorize(Roles = "...")]'ın frontend karşılığı.
 *   canActivate: [roleGuard(['Organizer', 'Admin'], '/admin/apply')]
 *
 * roles:      bu sayfaya kimler girebilir
 * redirectTo: yetkisi olmayan nereye gönderilsin (örn. normal kullanıcı -> "Organizatör Ol" sayfası)
 *
 * Fonksiyon döndüren fonksiyon (factory): her sayfa için farklı rol listesiyle ayrı bir guard oluşturabilmek için.
 * authGuard'dan sonra çalışır, yani buraya gelen kullanıcı zaten giriş yapmıştır.
 * Hatırlatma: bu sadece kullanıcıya doğru sayfayı göstermek için; asıl güvenlik backend'deki 403.
 */
export function roleGuard(roles: UserRole[], redirectTo: string): CanActivateFn {
  return () => {
    const auth = inject(AuthService);
    const router = inject(Router);

    return auth.hasRole(...roles) ? true : router.createUrlTree([redirectTo]);
  };
}
