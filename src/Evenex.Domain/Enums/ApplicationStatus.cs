namespace Evenex.Domain.Enums;

/// <summary>
/// Organizatör başvurusunun durumu.
///   Pending  (İnceleniyor): kullanıcı başvurdu, Admin henüz karar vermedi
///   Approved (Onaylandı):   Admin kabul etti, kullanıcının rolü Organizer oldu
///   Rejected (Reddedildi):  Admin reddetti; kullanıcı daha sonra yeniden başvurabilir
/// Veritabanında isim olarak ("Pending") saklanır, EventStatus gibi.
/// </summary>
public enum ApplicationStatus
{
    Pending,
    Approved,
    Rejected
}
