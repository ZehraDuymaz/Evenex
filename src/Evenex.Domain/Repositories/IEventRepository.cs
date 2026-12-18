using Evenex.Domain.Entities;

namespace Evenex.Domain.Repositories;

/// <summary>
/// Etkinlik verisine erişim sözleşmesi (interface). Domain katmanı sadece "ne yapılacağını" bilir;
/// "nasıl" yapılacağı (EF Core, SQL) Infrastructure katmanındaki implementasyondadır.
/// Ortak CRUD metotları IRepository&lt;Event&gt;'den gelir.
/// </summary>
public interface IEventRepository : IRepository<Event>
{
    // Aşağıdaki üç okuma, etkinliği mekânı ve satış bölümleriyle birlikte getirir (mekân adı, en düşük fiyat için).

    Task<Event?> GetWithDetailsAsync(int id);

    // Herkese açık liste: sadece yayındaki ve tarihi geçmemiş etkinlikler, en yakın tarih önce
    Task<IEnumerable<Event>> GetPublicAsync();

    // Bir organizatörün etkinlikleri (taslaklar dahil); organizerId null ise hepsi (Admin)
    Task<IEnumerable<Event>> GetManagedAsync(int? organizerId);

    // Bu mekânda iptal edilmemiş, yaklaşan etkinlik var mı? (varsa mekân silinemez)
    Task<bool> HasUpcomingAtVenueAsync(int venueId);
}
