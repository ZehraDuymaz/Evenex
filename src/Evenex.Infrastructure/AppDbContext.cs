using Microsoft.EntityFrameworkCore;
using Evenex.Domain.Entities;
using Evenex.Infrastructure.Converters;

namespace Evenex.Infrastructure;

/// <summary>
/// EF Core'un veritabanı ile konuştuğu ana sınıf. Her DbSet bir tabloya karşılık gelir.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base (options)
    {

    }
    public DbSet<Discount> Discounts { get; set; }
    public DbSet<Event> Events { get; set; }
    public DbSet<EventSection> EventSections { get; set; }
    public DbSet<OrganizerApplication> OrganizerApplications { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<Reservation> Reservations { get; set; }
    public DbSet<Seat> Seats { get; set; }
    public DbSet<Section> Sections { get; set; }
    public DbSet<Ticket> Tickets { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Venue> Venues { get; set; }

    // Konvansiyonlar: tek tek her property için değil, bir TÜR için toplu kural koyar.
    // Burada "projedeki bütün DateTime ve DateTime? alanları UtcDateTimeConverter'dan geçsin" diyoruz;
    // yeni bir tarih alanı eklendiğinde de otomatik geçerli olur, kimse unutamaz.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        // Nullable alanlar (ModifiedDate, HeldUntil) için de aynı converter; null değerler converter'a hiç gelmez
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Soft delete kullandığımız için fiziksel cascade delete'e hiç ihtiyacımız yok.
        // Tüm foreign key'leri Restrict yapıyoruz — bir kayıt, ona bağlı başka
        // kayıtlar varken asla otomatik silinmeyecek; silme işlemi her zaman
        // IsDeleted = true ile Application katmanında kontrollü şekilde yapılacak.
        foreach (var relationship in modelBuilder.Model.GetEntityTypes()
                     .SelectMany(e => e.GetForeignKeys()))
        {
            relationship.DeleteBehavior = DeleteBehavior.Restrict;
        }

        // Global query filter: Venues tablosuna yapılan her sorguya otomatik olarak
        // "WHERE IsDeleted = 0" eklenir. Böylece silinmiş mekânları her seferinde elle filtrelemek gerekmez.
        modelBuilder.Entity<Venue>().HasQueryFilter(v => !v.IsDeleted);

        // Etkinlik durumu veritabanına sayı (0,1,2) değil İSİM olarak ("Draft", "Published") yazılır:
        // eski kayıtlarda zaten "Draft" metni var, onlar olduğu gibi çalışmaya devam eder; tablo da okunaklı olur.
        // HasMaxLength(20): nvarchar(max) yerine kısa kolon (en uzun değer "Published" = 9 karakter).
        modelBuilder.Entity<Event>().Property(e => e.Status).HasConversion<string>().HasMaxLength(20);

        // 500: EventImageUrl.MaxLength ile aynı sınır
        modelBuilder.Entity<Event>().Property(e => e.ImageUrl).HasMaxLength(500);

        // RowVersion: SQL Server'ın "rowversion" tipi. Değerini her INSERT/UPDATE'te veritabanı KENDİSİ değiştirir.
        // EF bunu concurrency token olarak kullanır: UPDATE ... WHERE Id = @id AND RowVersion = @eskiDeger.
        // Bu arada başkası kaydı değiştirdiyse hiçbir satır güncellenmez ve EF DbUpdateConcurrencyException fırlatır;
        // böylece aynı anda gelen iki satış son yeri iki kez satamaz.
        modelBuilder.Entity<EventSection>().Property(es => es.RowVersion).IsRowVersion();

        // Aynı bölüm aynı etkinliğe iki kez eklenemez. HasFilter: silinmiş (soft delete) kayıtlar sayılmaz,
        // yani bir bölüm silinip sonra yeniden eklenebilir.
        modelBuilder.Entity<EventSection>()
            .HasIndex(es => new { es.EventId, es.SectionId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        // Başvuru durumu da Event.Status gibi isim olarak saklanır ("Pending")
        modelBuilder.Entity<OrganizerApplication>().Property(a => a.Status).HasConversion<string>().HasMaxLength(20);

        // Bir kullanıcının aynı anda en fazla BİR bekleyen başvurusu olabilir. Servis de kontrol ediyor; bu index
        // aynı anda gelen iki isteğe karşı veritabanı seviyesinde son güvence. Filtre sayesinde sonuçlanmış
        // (Approved/Rejected) eski başvurular sayılmaz, reddedilen kullanıcı yeniden başvurabilir.
        modelBuilder.Entity<OrganizerApplication>()
            .HasIndex(a => a.UserId)
            .IsUnique()
            .HasFilter("[Status] = 'Pending' AND [IsDeleted] = 0");

        // Para alanları: toplam 18 basamak, virgülden sonra 2 basamak (örn. 1234567890123456.78).
        // Belirtilmezse EF uyarı veriyor ve büyük değerler sessizce kırpılabiliyor.
        modelBuilder.Entity<EventSection>().Property(es => es.BasePrice).HasPrecision(18, 2);
        modelBuilder.Entity<Discount>().Property(d => d.Value).HasPrecision(18, 2);
        modelBuilder.Entity<Order>().Property(o => o.TotalAmount).HasPrecision(18, 2);

        base.OnModelCreating(modelBuilder);
    }
}
