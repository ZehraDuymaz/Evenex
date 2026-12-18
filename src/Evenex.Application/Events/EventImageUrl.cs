namespace Evenex.Application.Events;

/// <summary>
/// Etkinlik görselinin adresini kaydetmeden önce kontrol eder. Dosyayı biz saklamıyoruz, sadece internetteki adresini.
/// Görsel isteğe bağlı: boş bırakılırsa null döner ve ekranda renkli kapak gösterilir.
/// </summary>
public static class EventImageUrl
{
    public const int MaxLength = 500;

    public static string? Normalize(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;

        // Sadece http/https: "javascript:..." veya "file:..." gibi adresler kabul edilmez (400 Bad Request)
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            throw new ArgumentException("Görsel adresi http:// veya https:// ile başlayan geçerli bir adres olmalı.");

        if (uri.AbsoluteUri.Length > MaxLength)
            throw new ArgumentException($"Görsel adresi en fazla {MaxLength} karakter olabilir.");

        return uri.AbsoluteUri;
    }
}
