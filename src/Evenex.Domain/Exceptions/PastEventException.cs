namespace Evenex.Domain.Exceptions;

/// <summary>
/// Tarihi geçmiş bir etkinlikte değişiklik denendiğinde fırlatılır (örn. geçmiş konserin kontenjanını değiştirmek).
/// Geçmiş etkinlik artık "tarih" oldu: durumu ne olursa olsun (Taslak bile olsa) salt okunur.
/// DomainException'dan türediği için GlobalExceptionHandler bunu 409 Conflict olarak döner.
/// </summary>
public class PastEventException : DomainException
{
    public PastEventException(string action)
        : base($"Tarihi geçmiş etkinlikte {action} yapılamaz.") { }
}
