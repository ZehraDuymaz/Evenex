using AutoMapper;
using Evenex.Application.Abstractions;
using Evenex.Application.Common;
using Evenex.Domain.Entities;
using Evenex.Domain.Repositories;

namespace Evenex.Application.VenueSections;

/// <summary>
/// Mekân bölümleri (Section) için iş kuralları. Her bölüm bir mekâna (Venue) aittir.
/// Bölümün ayrı bir sahibi yok: mekânı kim yönetebiliyorsa bölümlerini de o yönetir.
/// </summary>
public class SectionService
{
    private readonly ISectionRepository _sectionRepo;
    private readonly IVenueRepository _venueRepo;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public SectionService (IUnitOfWork unitOfWork, ISectionRepository sectionRepo, IVenueRepository venueRepo, ICurrentUserService currentUser, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _sectionRepo = sectionRepo;
        _venueRepo = venueRepo;
        _currentUser = currentUser;
        _mapper = mapper;
    }

    // venueId gerçek int: URL'deki hash'i controller'daki [HashId] çözdü
    public async Task<IEnumerable<SectionResponseDto>> GetSectionsByVenueAsync (int venueId)
    {
        var sections = await _sectionRepo.GetSectionsByVenueIdAsync(venueId);
        return _mapper.Map<List<SectionResponseDto>>(sections);
    }

    public async Task<SectionResponseDto> CreateVenueSectionAsync (CreateSectionDto dto)
    {
        // dto.VenueId gerçek int (JSON'dan gelirken [HashId] çözdü).
        // Bölüm eklenecek mekân gerçekten var mı (ve silinmemiş mi)?
        var venue = await _venueRepo.GetByIdAsync(dto.VenueId)
            ?? throw new KeyNotFoundException("Mekan bulunamadı.");
        _currentUser.EnsureCanManage(venue);   // başkasının mekânına bölüm eklenemez (403)

        // Name, Type ve VenueId AutoMapper ile doluyor
        var newSection = _mapper.Map<Section>(dto);

        await _sectionRepo.AddAsync(newSection);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<SectionResponseDto>(newSection);
    }
}
