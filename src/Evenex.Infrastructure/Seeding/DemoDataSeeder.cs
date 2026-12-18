using Evenex.Domain.Entities;
using Evenex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Evenex.Infrastructure.Seeding;

/// <summary>
/// Ekranlar boş görünmesin diye örnek mekân, bölüm ve (görselli) etkinlik ekler. Kendiliğinden ÇALIŞMAZ;
/// sadece Development ortamında ve istendiğinde:
///   dotnet run --project src/Evenex.Api -- --SeedDemoData true
///
/// Kayıtların sahibi ilk Admin'dir. Tarihler bugüne göre hesaplanır, böylece etkinlikler hep "yaklaşan" olur.
/// Örnek etkinlikler zaten varsa hiçbir şey yapmaz; iki kez çalıştırmak kopya oluşturmaz.
/// </summary>
public static class DemoDataSeeder
{
    private record DemoSection(string Name, SectionType Type, int Capacity);
    private record DemoVenue(string Name, string Address, DemoSection[] Sections);
    // Prices: mekânın bölümleriyle aynı sırada
    private record DemoEvent(string Title, int Venue, int Days, string Photo, string Description, decimal[] Prices,
        EventStatus Status = EventStatus.Published);

    private static readonly DemoVenue[] Venues =
    [
        new("Zorlu PSM", "Beşiktaş, İstanbul",
            [new("Parter", SectionType.Seated, 400), new("Balkon", SectionType.Seated, 250)]),
        new("Harbiye Açıkhava", "Şişli, İstanbul",
            [new("Sahne Önü", SectionType.Standing, 800), new("Tribün", SectionType.Seated, 2000)]),
        new("CerModern", "Çankaya, Ankara",
            [new("Salon", SectionType.Seated, 300)]),
        new("Kültürpark Açıkhava", "Konak, İzmir",
            [new("Sahne Önü", SectionType.Standing, 600), new("Tribün", SectionType.Seated, 1500)]),
        new("Sinan Erdem Spor Salonu", "Bakırköy, İstanbul",
            [new("Saha Kenarı", SectionType.Seated, 200), new("Alt Tribün", SectionType.Seated, 3000), new("Üst Tribün", SectionType.Seated, 5000)])
    ];

    private static readonly DemoEvent[] Events =
    [
        new("Caz Gecesi", 0, 5, "1415201364774-f6f0bb35f28f", "Saksafon, kontrbas ve piyano eşliğinde sıcak bir kış akşamı.", [750, 450]),
        new("Yeni Yıl Konseri", 1, 12, "1514525253161-7a46d19cd819", "Işık gösterileri ve dans müziğiyle yeni yıla birlikte giriyoruz.", [900, 600]),
        new("Perdenin Ardında", 0, 18, "1503095396549-807759245b35", "Üç oyuncu, tek perde ve sahne arkasında kalan sırlar üzerine bir oyun.", [500, 300]),
        new("Açık Mikrofon Gecesi", 2, 22, "1507676184212-d03ab07a01bf", "Yeni sesler sahnede! Şarkı, şiir ve kısa hikayelerle samimi bir gece.", [150]),
        new("Senfoni Akşamları", 0, 27, "1465847899084-d164df4dedc6", "Yaylı çalgılar orkestrasından klasik müziğin sevilen eserleri.", [850, 550]),
        new("Basketbol Yıldızlar Maçı", 4, 33, "1546519638-68e109498ffc", "Sezonun en iyi oyuncuları tek maçta karşı karşıya geliyor.", [1500, 600, 250]),
        new("Rock Festivali", 3, 45, "1470229722913-7c0e2dbbafd3", "Altı grup, iki sahne ve gün boyu süren müzik.", [1100, 700]),
        new("Stand-up: Tek Kişilik Kalabalık", 2, 52, "1511671782779-c97d3d27a1d4", "Günlük hayatın küçük dertlerine büyük kahkahalar.", [350]),
        new("Teknoloji Konuşmaları", 2, 60, "1540575467063-178a50c2df87", "Yazılım, tasarım ve yapay zeka üzerine kısa konuşmalar.", [200]),
        new("Bir Yaz Gecesi Oyunu", 3, 75, "1585699324551-f6c309eedeca", "Açık havada, yıldızların altında iki perdelik bir komedi.", [400, 280]),
        // Yönetim panelinde farklı durumlar da görünsün: bunlar ana sayfada ÇIKMAZ
        new("Elektronik Müzik Gecesi", 1, 90, "1493225457124-a3eb161ffa5f", "Programı henüz hazırlanıyor.", [650, 400], EventStatus.Draft),
        new("Gece Koşusu Kapanış Konseri", 3, 40, "1552674605-db6ffd4facb5", "Koşu sonrası açık hava konseri.", [300, 200], EventStatus.Cancelled)
    ];

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoDataSeeder");
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var admin = await db.Users.Where(u => u.Role == UserRole.Admin && !u.IsDeleted).OrderBy(u => u.Id).FirstOrDefaultAsync();
        if (admin is null)
        {
            logger.LogWarning("Admin yok, örnek veriler eklenmedi. Önce Admin:Email / Admin:Password ayarlayın.");
            return;
        }

        var titles = Events.Select(e => e.Title).ToList();
        if (await db.Events.AnyAsync(e => !e.IsDeleted && e.OrganizerId == admin.Id && titles.Contains(e.Title)))
        {
            logger.LogInformation("Örnek veriler zaten var, tekrar eklenmedi.");
            return;
        }

        // Transaction: yarıda hata olursa hiçbiri kalmasın (ya hepsi ya hiçbiri)
        await using var transaction = await db.Database.BeginTransactionAsync();

        var venues = Venues.Select(v => new Venue { OrganizerId = admin.Id, Name = v.Name, Address = v.Address }).ToList();
        db.Venues.AddRange(venues);
        var events = Events.Select(e => new Event
        {
            OrganizerId = admin.Id,
            Venue = venues[e.Venue],
            Title = e.Title,
            Description = e.Description,
            ImageUrl = $"https://images.unsplash.com/photo-{e.Photo}?auto=format&fit=crop&q=80&w=1400",
            EventDate = DateTime.UtcNow.Date.AddDays(e.Days).AddHours(17) // 17:00 UTC = Türkiye'de 20:00
        }).ToList();
        db.Events.AddRange(events);
        var sections = Venues.Select((v, i) => v.Sections
            .Select(s => new Section { Venue = venues[i], Name = s.Name, Type = s.Type }).ToList()).ToList();
        db.Sections.AddRange(sections.SelectMany(s => s));
        await db.SaveChangesAsync(); // id'ler burada oluşuyor; EventSection.Create id istiyor

        for (var i = 0; i < Events.Length; i++)
        {
            var demo = Events[i];
            for (var s = 0; s < demo.Prices.Length; s++)
                db.EventSections.Add(EventSection.Create(
                    events[i].Id, sections[demo.Venue][s].Id, demo.Prices[s], Venues[demo.Venue].Sections[s].Capacity));

            // Durumu elle yazmıyoruz; gerçek kurallardan (Publish/Cancel) geçiyor
            if (demo.Status != EventStatus.Draft) events[i].Publish(demo.Prices.Length);
            if (demo.Status == EventStatus.Cancelled) events[i].Cancel();
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        logger.LogInformation("{Venues} örnek mekan ve {Events} örnek etkinlik eklendi.", venues.Count, events.Count);
    }
}
