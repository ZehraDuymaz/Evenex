using Evenex.Domain.Entities;
using Evenex.Domain.Enums;
using Evenex.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Evenex.Infrastructure.Repositories;

/// <summary>
/// Etkinlik sorguları. Tüm CRUD kodu Repository&lt;Event&gt;'den miras gelir;
/// silinmiş etkinlikler orada "yok" sayılır, id ile de getirilemez.
/// </summary>
public class EventRepository : Repository<Event>, IEventRepository
{
    public EventRepository(AppDbContext db) : base(db) { }

    // Okuma sorgularının ortak başlangıcı. IQueryable: henüz SQL çalışmadı, üstüne Where/OrderBy eklenebilir.
    private IQueryable<Event> WithDetails => _set
        // AsNoTracking: sadece göstereceğiz, değiştirmeyeceğiz; EF'nin takip etmesine gerek yok
        .AsNoTracking()
        // Venue'daki "silinmişleri gizle" filtresi burada kapalı: mekân sonradan silindiyse
        // geçmiş etkinliği de listeden kaybolmasın. Etkinliğin kendi IsDeleted kontrolü aşağıda.
        .IgnoreQueryFilters()
        .Include(e => e.Venue)
        .Include(e => e.EventSections.Where(es => !es.IsDeleted))
        .Where(e => !e.IsDeleted);

    public Task<Event?> GetWithDetailsAsync(int id)
        => WithDetails.FirstOrDefaultAsync(e => e.Id == id);

    public async Task<IEnumerable<Event>> GetPublicAsync()
    {
        var now = DateTime.UtcNow;
        return await WithDetails
            .Where(e => e.Status == EventStatus.Published && e.EventDate > now)
            .OrderBy(e => e.EventDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<Event>> GetManagedAsync(int? organizerId)
        => await WithDetails.Where(e => organizerId == null || e.OrganizerId == organizerId).ToListAsync();

    public Task<bool> HasUpcomingAtVenueAsync(int venueId)
    {
        var now = DateTime.UtcNow;
        return _set.AnyAsync(e => e.VenueId == venueId && !e.IsDeleted
            && e.Status != EventStatus.Cancelled && e.EventDate > now);
    }
}
