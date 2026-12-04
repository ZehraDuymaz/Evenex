import { TestBed } from '@angular/core/testing';
import { Router, UrlTree, provideRouter } from '@angular/router';
import { roleGuard } from './role.guard';
import { AuthService } from '../services/auth.service';
import { UserRole } from '../models/api.models';

describe('roleGuard', () => {
  // Gerçek AuthService yerine sadece hasRole'ü olan sahte bir nesne: rolü testte biz seçiyoruz
  function runGuard(currentRole: UserRole | null, allowed: UserRole[]) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { hasRole: (...roles: UserRole[]) => currentRole !== null && roles.includes(currentRole) } }
      ]
    });
    const guard = roleGuard(allowed, '/admin/apply');
    // Guard'lar inject() kullandığı için Angular'ın "injection context"i içinde çalıştırılmalı
    return TestBed.runInInjectionContext(() => guard({} as never, {} as never));
  }

  it('izinli role sahip kullanıcıyı içeri alır', () => {
    expect(runGuard('Organizer', ['Organizer', 'Admin'])).toBe(true);
  });

  it('izni olmayan kullanıcıyı verilen sayfaya yönlendirir', () => {
    const result = runGuard('User', ['Organizer', 'Admin']);
    expect(result instanceof UrlTree).toBe(true);
    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/admin/apply');
  });
});
