using Evenex.Domain.Common;
using Evenex.Domain.Enums;
using Evenex.Domain.Exceptions;

namespace Evenex.Domain.Entities;

/// <summary>
/// Organizatör başvurusu. Herkes "User" olarak kayıt olur; etkinlik düzenlemek isteyen bu formu doldurur,
/// bir Admin inceleyip onaylarsa kullanıcının rolü Organizer olur.
///
/// Event gibi durumlu (state machine) bir entity:
///   Pending ──Approve──▶ Approved
///      └─────Reject───▶ Rejected
/// Sonuçlanmış (Approved/Rejected) başvuru bir daha değişmez. Reddedilen kullanıcı YENİ bir başvuru açar;
/// böylece eski başvurular ve red sebepleri geçmiş olarak kalır.
/// </summary>
public class OrganizerApplication : BaseEntity
{
    // Başvuran kullanıcı (foreign key + navigation)
    public int UserId { get; private set; }
    public User User { get; private set; } = default!;

    // Formdaki alanlar
    public string OrganizationName { get; private set; } = default!;
    public string PhoneNumber { get; private set; } = default!;
    public string Description { get; private set; } = default!;  // "Ne tür etkinlikler düzenliyorsunuz?"

    // private set: durum sadece Approve/Reject ile değişebilir, kurallar atlanamaz
    public ApplicationStatus Status { get; private set; } = ApplicationStatus.Pending;

    // Admin'in kararı: ne zaman verildi, (reddedildiyse) sebebi ne
    public DateTime? ReviewedDate { get; private set; }
    public string? ReviewNote { get; private set; }

    // EF Core veritabanından okurken nesneyi oluşturabilsin diye boş constructor (dışarıya kapalı)
    private OrganizerApplication() { }

    /// <summary>
    /// Yeni başvuru oluşturur. "Bu kullanıcı başvurabilir mi?" (rolü, bekleyen başvurusu) kontrolü
    /// başka kayıtlara bakmayı gerektirdiği için serviste; burada sadece formun kendisi doğrulanıyor.
    /// </summary>
    public static OrganizerApplication Create(int userId, string organizationName, string phoneNumber, string description)
    {
        if (string.IsNullOrWhiteSpace(organizationName))
            throw new ArgumentException("Organizasyon adı zorunludur.");
        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new ArgumentException("Telefon numarası zorunludur.");
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Açıklama zorunludur.");

        return new OrganizerApplication
        {
            UserId = userId,
            OrganizationName = organizationName.Trim(),
            PhoneNumber = phoneNumber.Trim(),
            Description = description.Trim()
        };
    }

    /// <summary>Başvuruyu onaylar. Kullanıcının rolünü değiştirmek servisin işi (User başka bir entity).</summary>
    public void Approve()
    {
        EnsurePending();
        Status = ApplicationStatus.Approved;
        ReviewedDate = DateTime.UtcNow;
    }

    /// <summary>Başvuruyu reddeder. Sebep zorunlu: kullanıcı neden reddedildiğini görüp düzeltebilsin.</summary>
    public void Reject(string note)
    {
        EnsurePending();
        if (string.IsNullOrWhiteSpace(note))
            throw new ArgumentException("Red sebebi zorunludur.");

        Status = ApplicationStatus.Rejected;
        ReviewedDate = DateTime.UtcNow;
        ReviewNote = note.Trim();
    }

    // Sadece bekleyen başvuruya karar verilebilir (aynı başvuru iki kez onaylanamaz / onaylanmış reddedilemez)
    private void EnsurePending()
    {
        if (Status != ApplicationStatus.Pending)
            throw new InvalidApplicationException("Bu başvuru zaten sonuçlandırılmış.");
    }
}
