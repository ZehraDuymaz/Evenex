using Evenex.Domain.Entities;
using Evenex.Domain.Enums;
using Evenex.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Evenex.Infrastructure.Repositories;

/// <summary>
/// Organizatör başvurusu sorguları. Ortak CRUD Repository&lt;OrganizerApplication&gt;'den gelir.
/// </summary>
public class OrganizerApplicationRepository : Repository<OrganizerApplication>, IOrganizerApplicationRepository
{
    public OrganizerApplicationRepository(AppDbContext db) : base(db) { }

    // En yeni başvuru = en büyük CreatedDate. Aynı anda iki başvuru olmadığı için sıralama yeterli.
    public Task<OrganizerApplication?> GetLatestByUserIdAsync(int userId)
        => _set.Where(a => a.UserId == userId && !a.IsDeleted)
               .OrderByDescending(a => a.CreatedDate)
               .FirstOrDefaultAsync();

    public Task<bool> HasPendingAsync(int userId)
        => _set.AnyAsync(a => a.UserId == userId && a.Status == ApplicationStatus.Pending && !a.IsDeleted);

    // Include: başvuruyla birlikte User tablosunu da JOIN'le getir (email'i göstermek için).
    // Include olmadan a.User boş (null) kalırdı; EF ilişkili tabloları kendiliğinden yüklemez.
    public async Task<IEnumerable<OrganizerApplication>> GetAllWithUserAsync(ApplicationStatus? status)
    {
        var query = _set.Include(a => a.User).Where(a => !a.IsDeleted);

        // Filtre sadece verildiyse eklenir; IQueryable olduğu için SQL'e WHERE olarak gider
        if (status is not null)
            query = query.Where(a => a.Status == status);

        // Eski başvurular en altta: Admin önce en yenilerini görsün
        return await query.OrderByDescending(a => a.CreatedDate).ToListAsync();
    }

    public Task<OrganizerApplication?> GetByIdWithUserAsync(int id)
        => _set.Include(a => a.User).FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);
}
