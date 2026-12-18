import { RenderMode, ServerRoute } from '@angular/ssr';

export const serverRoutes: ServerRoute[] = [
  // Giriş gerektiren / kullanıcıya özel sayfalar sadece tarayıcıda çizilir (RenderMode.Client).
  // Build sırasında önceden çizilseydi (Prerender) sunucuda token olmadığı için guard hep
  // "giriş yapılmamış" sanıp login'e yönlendiren bir sayfa üretirdi.
  { path: 'admin/**', renderMode: RenderMode.Client },
  { path: 'auth/**', renderMode: RenderMode.Client },
  // Ana sayfa ve etkinlik sayfası API'den canlı veri gösteriyor. Build sırasında çizilseydi (Prerender)
  // herkes o anki eski listeyi görürdü.
  { path: '', renderMode: RenderMode.Client },
  { path: 'events/:id', renderMode: RenderMode.Client },
  {
    path: '**',
    renderMode: RenderMode.Prerender
  }
];
