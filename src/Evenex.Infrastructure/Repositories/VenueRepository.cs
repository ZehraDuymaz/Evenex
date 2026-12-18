using Evenex.Domain.Entities;
using Evenex.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Evenex.Infrastructure.Repositories;

/// <summary>
/// Mekân sorguları. Tüm CRUD kodu Repository&lt;Venue&gt;'den miras gelir.
/// Not: AppDbContext'teki global query filter sayesinde silinmiş mekânlar hiçbir sorguda gelmez.
/// </summary>
public class VenueRepository : Repository<Venue>, IVenueRepository
{
    // base(db): gelen AppDbContext'i üst sınıfın (Repository<Venue>) constructor'ına iletir
    public VenueRepository(AppDbContext db) : base(db) { }

    public async Task<IEnumerable<Venue>> GetManagedAsync(int? organizerId)
        => await _set.Where(v => organizerId == null || v.OrganizerId == organizerId).ToListAsync();
}
