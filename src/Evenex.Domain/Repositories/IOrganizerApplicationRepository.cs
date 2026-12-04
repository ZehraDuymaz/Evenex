using Evenex.Domain.Entities;
using Evenex.Domain.Enums;

namespace Evenex.Domain.Repositories;

/// <summary>
/// Organizatör başvurusu verisine erişim sözleşmesi. Ortak CRUD IRepository&lt;OrganizerApplication&gt;'den gelir.
/// </summary>
public interface IOrganizerApplicationRepository : IRepository<OrganizerApplication>
{
    // Kullanıcının en son başvurusu (başvuru sayfasında durumunu göstermek için), yoksa null
    Task<OrganizerApplication?> GetLatestByUserIdAsync(int userId);

    // Kullanıcının bekleyen bir başvurusu var mı? (aynı anda iki bekleyen başvuru olmasın)
    Task<bool> HasPendingAsync(int userId);

    // Admin listesi: başvuranın email'i de lazım olduğu için User ile birlikte getirir.
    // status null ise hepsi, doluysa sadece o durumdakiler.
    Task<IEnumerable<OrganizerApplication>> GetAllWithUserAsync(ApplicationStatus? status);

    // Onay/red için: başvuruyu, rolü değiştirilecek kullanıcıyla birlikte getirir
    Task<OrganizerApplication?> GetByIdWithUserAsync(int id);
}
