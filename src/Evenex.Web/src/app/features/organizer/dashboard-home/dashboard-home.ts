import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-dashboard-home',
  imports: [RouterLink],
  templateUrl: './dashboard-home.html',
  styleUrl: './dashboard-home.scss',
})
export class DashboardHome {
  // Rolü okumak için (normal kullanıcıya "organizatör başvurusu yapın" kutusunu göstermek)
  readonly auth = inject(AuthService);
}
