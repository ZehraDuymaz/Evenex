using AutoMapper;
using Evenex.Application.Abstractions;
using Evenex.Application.Common;
using Evenex.Domain.Entities;
using Evenex.Domain.Enums;
using Evenex.Domain.Exceptions;
using Evenex.Domain.Repositories;

namespace Evenex.Application.Events;

/// <summary>
/// Etkinlik iş kuralları. Controller ile repository arasında durur:
/// id'leri çözer, kuralları kontrol eder, entity ↔ DTO dönüşümünü AutoMapper'a yaptırır.
/// </summary>
public class EventService
{
    private readonly IEventRepository _eventRepo;
    private readonly IVenueRepository _venueRepo;
    private readonly IEventSectionRepository _eventSectionRepo;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public EventService (IEventRepository eventRepo, IVenueRepository venueRepo, IEventSectionRepository eventSectionRepo, ICurrentUserService currentUser, IUnitOfWork unitOfWork, IMapper mapper)
    {
        _eventRepo = eventRepo;
        _venueRepo = venueRepo;
        _eventSectionRepo = eventSectionRepo;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<EventResponseDto> CreateEventAsync (CreateEventDto dto)
    {
        // ArgumentException -> GlobalExceptionHandler bunu 400 Bad Request'e çevirir
        if (dto.EventDate < DateTime.UtcNow)
            throw new ArgumentException("Sadece gelecek tarihler için etkinlik oluşturulabilir.");

        // dto.VenueId gerçek int (JSON'dan gelirken [HashId] çözdü).
        // Mekân gerçekten var mı? (Sahibi olmak gerekmiyor: her organizatör her mekânda etkinlik açabilir.)
        // Kontrol etmezsek SaveChanges'ta foreign key hatası (500) alırız.
        _ = await _venueRepo.GetByIdAsync(dto.VenueId)
            ?? throw new KeyNotFoundException("Mekan bulunamadı.");

        // with: record'un, sadece ImageUrl'i kontrol edilmiş haliyle değişen bir kopyası (geçersiz adres 400 döner)
        dto = dto with { ImageUrl = EventImageUrl.Normalize(dto.ImageUrl) };

        // Title, Description, EventDate, ImageUrl ve VenueId AutoMapper ile doluyor.
        // Created* alanlarını AuditInterceptor kaydederken otomatik dolduruyor.
        var newEvent = _mapper.Map<Event>(dto);
        newEvent.OrganizerId = _currentUser.Id;   // sahibi: token'daki kullanıcı
        // Status burada set edilmiyor: Event entity'si her zaman Draft başlıyor (bkz. Event.Status)

        await _eventRepo.AddAsync(newEvent);
        // SaveChanges'tan sonra veritabanı newEvent.Id'yi doldurmuş olur
        await _unitOfWork.SaveChangesAsync();

        return await GetDtoAsync(newEvent.Id);
    }

    public async Task<EventResponseDto> GetEventByIdAsync (int id)
    {
        var foundEvent = await _eventRepo.GetWithDetailsAsync(id);

        // Başkasının taslağı için de 404 (403 değil): 403 "böyle bir etkinlik var ama göremezsin" demek olurdu
        if (foundEvent is null || !_currentUser.CanView(foundEvent))
            throw new KeyNotFoundException("Etkinlik bulunamadı.");

        return _mapper.Map<EventResponseDto>(foundEvent);
    }

    // Ana sayfa: herkese açık, sadece yayındaki ve yaklaşan etkinlikler
    public async Task<IEnumerable<EventResponseDto>> GetPublicEventsAsync ()
        => _mapper.Map<List<EventResponseDto>>(await _eventRepo.GetPublicAsync());

    // Yönetim paneli: organizatör kendi etkinliklerini (taslaklar dahil), Admin hepsini görür
    public async Task<IEnumerable<EventResponseDto>> GetMineAsync ()
        => _mapper.Map<List<EventResponseDto>>(await _eventRepo.GetManagedAsync(_currentUser.OwnerFilter()));

    public async Task<EventResponseDto> UpdateAsync(int id, UpdateEventDto dto)
    {
        if (dto.EventDate < DateTime.UtcNow)
            throw new ArgumentException("Etkinlik tarihi geçmiş bir tarihe alınamaz.");

        var existingEvent = await GetEventAsync(id);
        _currentUser.EnsureCanManage(existingEvent);   // başkasının etkinliğiyse 403

        // Tarihi geçmiş etkinlik salt okunur; yeni bir tarih vererek "canlandırılamaz" (409 Conflict)
        existingEvent.EnsureNotPast("güncelleme");

        // İptal edilmiş etkinlik artık düzenlenemez (409 Conflict)
        if (existingEvent.Status == EventStatus.Cancelled)
            throw new InvalidEventStatusException(existingEvent.Status, "güncelleme");

        dto = dto with { ImageUrl = EventImageUrl.Normalize(dto.ImageUrl) };

        // Map(kaynak, hedef): yeni nesne oluşturmaz, var olan entity'nin alanlarını DTO'dakilerle günceller
        _mapper.Map(dto, existingEvent);

        await _eventRepo.UpdateAsync(existingEvent);
        await _unitOfWork.SaveChangesAsync();

        return await GetDtoAsync(existingEvent.Id);
    }

    public async Task DeleteAsync (int id)
    {
        var existingEvent = await GetEventAsync(id);
        _currentUser.EnsureCanManage(existingEvent);

        await _eventRepo.SoftDeleteAsync(existingEvent);
        await _unitOfWork.SaveChangesAsync();
    }

    // ---------- Durum değiştirme (yayınla / iptal et) ----------
    // Kuralların kendisi Event entity'sinde (Publish/Cancel). Servisin işi sadece: kaydı getir,
    // entity'ye "yayınla" de, kaydet (kim/ne zaman bilgisini AuditInterceptor yazıyor). Kural ihlalinde entity 409'a dönen hata fırlatır.

    // Yayınlamak için etkinliğin kaç aktif satış bölümü olduğunu veritabanından sorup entity'ye veriyoruz;
    // "bölüm yoksa yayınlanamaz" kuralının kendisi Event.Publish içinde.
    public Task<EventResponseDto> PublishAsync(int id)
        => ChangeStatusAsync(id, async e => e.Publish(await _eventSectionRepo.CountByEventIdAsync(e.Id)));

    public Task<EventResponseDto> CancelAsync(int id)
        => ChangeStatusAsync(id, e => { e.Cancel(); return Task.CompletedTask; });

    // Yayınla ve iptal et aynı adımlardan geçiyor; sadece ortadaki işlem farklı.
    // Func<Event, Task> = "bir Event alan ve beklenebilir (async) bir iş yapan fonksiyon".
    // Async olmasının sebebi: yayınlamadan önce bölüm sayısını veritabanından sormamız gerekiyor.
    private async Task<EventResponseDto> ChangeStatusAsync(int id, Func<Event, Task> transition)
    {
        var existingEvent = await GetEventAsync(id);
        _currentUser.EnsureCanManage(existingEvent);

        await transition(existingEvent);

        await _eventRepo.UpdateAsync(existingEvent);
        await _unitOfWork.SaveChangesAsync();

        return await GetDtoAsync(existingEvent.Id);
    }

    // Kayıttan sonra cevabı hazırlar: mekân adı ve en düşük fiyat da lazım olduğu için detaylarıyla yeniden okuyoruz
    private async Task<EventResponseDto> GetDtoAsync(int id)
        => _mapper.Map<EventResponseDto>(await _eventRepo.GetWithDetailsAsync(id));

    // "Kaydı getir, yoksa 404" tek yerde. id gerçek int (URL'deki hash'i [HashId] çözdü);
    // mesajda yazmıyoruz ki gerçek id dışarı sızmasın.
    private async Task<Event> GetEventAsync(int id)
        => await _eventRepo.GetByIdAsync(id) ?? throw new KeyNotFoundException("Etkinlik bulunamadı.");
}
