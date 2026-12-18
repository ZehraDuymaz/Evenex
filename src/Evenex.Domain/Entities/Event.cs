using Evenex.Domain.Common;
using Evenex.Domain.Enums;
using Evenex.Domain.Exceptions;

namespace Evenex.Domain.Entities;

/// <summary>
/// Etkinlik (konser, tiyatro, maç...). Her etkinlik tek bir mekânda (Venue) yapılır.
/// Bilet fiyatı ve kontenjan etkinliğin kendisinde değil, EventSection'larda tutulur:
/// aynı mekânın bölümleri farklı etkinliklerde farklı fiyata satılabilsin diye.
/// </summary>
public class Event : BaseEntity, IOwnedEntity
{
    // Kaydın sahibi. Oluşturulurken token'daki kullanıcıdan alınır (istekten ASLA, yoksa başkası adına
    // kayıt açılabilirdi) ve bir daha değişmez.
    public int OrganizerId { get; set; }
    public User Organizer { get; set; } = default!;

    // Foreign key + navigation property ikilisi: VenueId veritabanındaki kolon,
    // Venue ise EF Core'un o id'den bulup doldurabildiği nesnenin kendisi.
    public int VenueId { get; set; }
    public Venue Venue { get; set; } = default!;

    public string Title { get; set; } = default!;
    // required: nesne oluşturulurken bu alan verilmek zorunda, yoksa derleme hatası
    public required string Description { get; set; }
    public DateTime EventDate { get; set; }
    // Kapak görselinin internet adresi. İsteğe bağlı; null ise ekranda renkli kapak gösterilir.
    public string? ImageUrl { get; set; }
    // Yeni etkinlik her zaman taslak başlar.
    // private set: durumu dışarıdan kimse "event.Status = ..." diye değiştiremez; sadece aşağıdaki
    // Publish/Cancel metotları değiştirebilir. Böylece kurallar atlanamaz.
    // (EF Core private set'e veritabanından okurken yazabiliyor, sorun değil.)
    public EventStatus Status { get; private set; } = EventStatus.Draft;

    // Bu etkinlikte satışa açılan bölümler (fiyat + kontenjan bilgisiyle)
    public ICollection<EventSection> EventSections { get; set; } = new List<EventSection>();

    /// <summary>
    /// Etkinliğin tarihi geçti mi? Geçtiyse etkinlik salt okunur: güncellenemez, yayınlanamaz,
    /// iptal edilemez, bölümleri değiştirilemez. Silmek (soft delete) serbest, liste temizliği için.
    /// </summary>
    public bool IsPast => EventDate < DateTime.UtcNow;

    /// <summary>Geçmiş etkinlikte değişiklik denenirse 409 döndüren kontrol. action: hata mesajında ne denendiği.</summary>
    public void EnsureNotPast(string action)
    {
        if (IsPast)
            throw new PastEventException(action);
    }

    // ---------- Durum geçişleri (iş kuralları entity'nin içinde) ----------
    // Kurallar burada olunca hangi servis çağırırsa çağırsın aynı kurallar geçerli; tek bir yerde yazılı.

    /// <summary>
    /// Taslağı yayına alır. Sadece Draft durumundan ve en az bir satış bölümü varsa yapılabilir.
    /// activeSectionCount: bu etkinliğin silinmemiş EventSection sayısı. Sayıyı servis veritabanından
    /// alıp veriyor; böylece entity veritabanını bilmek zorunda kalmıyor, kural yine burada yazılı.
    /// </summary>
    public void Publish(int activeSectionCount)
    {
        if (Status != EventStatus.Draft)
            throw new InvalidEventStatusException(Status, "yayınlama");

        // Geçmiş tarihli bir etkinliği yayınlamanın anlamı yok
        EnsureNotPast("yayınlama");

        // Satılacak hiçbir bölüm yoksa yayınlamak anlamsız: kimse bilet alamaz
        if (activeSectionCount == 0)
            throw new InvalidEventStatusException(Status, "satış bölümü olmadan yayınlama");

        Status = EventStatus.Published;
    }

    /// <summary>
    /// Satış bölümleri (EventSection) eklenip/değiştirilip/silinebilir mi? Sadece taslakken VE tarihi geçmemişken.
    /// Yayındayken bilet satılmış olabilir, iptal edilmişse zaten değişiklik anlamsız.
    /// Tarih kontrolü olmadan, hiç yayınlanmamış (Taslak kalmış) geçmiş bir etkinliğin kontenjanı değiştirilebiliyordu.
    /// </summary>
    public void EnsureSectionsEditable()
    {
        EnsureNotPast("satış bölümü değişikliği");

        if (Status != EventStatus.Draft)
            throw new InvalidEventStatusException(Status, "satış bölümü değişikliği");
    }

    /// <summary>Etkinliği iptal eder. Zaten iptal edilmişse veya tarihi geçmişse iptal edilemez.</summary>
    public void Cancel()
    {
        // Olmuş bitmiş bir etkinliği iptal etmek anlamsız
        EnsureNotPast("iptal");

        if (Status == EventStatus.Cancelled)
            throw new InvalidEventStatusException(Status, "iptal");

        Status = EventStatus.Cancelled;
    }
}
