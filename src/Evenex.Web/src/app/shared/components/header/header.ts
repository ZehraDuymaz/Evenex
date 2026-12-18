import { Component, Input, Output, EventEmitter, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './header.html',
  styleUrl: './header.scss'
})
export class Header {
  @Input() isDarkMode = false;
  @Output() toggleTheme = new EventEmitter<void>();

  // Giriş yapılmışsa "Hesabım", yapılmamışsa "Giriş Yap" göstermek için
  readonly auth = inject(AuthService);

  isSidebarOpen = false;

  toggleSidebar() {
    this.isSidebarOpen = !this.isSidebarOpen;
  }

  logout() {
    this.toggleSidebar();
    this.auth.logout();
  }
}
