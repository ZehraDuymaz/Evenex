using AutoMapper;
using Evenex.Application.Abstractions;
using Evenex.Domain.Entities;
using Evenex.Domain.Enums;
using Evenex.Domain.Exceptions;
using Evenex.Domain.Repositories;

namespace Evenex.Application.OrganizerApplications;

/// <summary>
/// Organizatör başvuru akışı: kullanıcı başvurur → Admin onaylar/reddeder → onaylanırsa rolü Organizer olur.
///
/// Kuralların dağılımı:
///   OrganizerApplication entity'si -> form alanları dolu mu, sadece bekleyen başvuruya karar verilebilir
///   User entity'si                 -> PromoteToOrganizer (rol değişimi)
///   Bu servis                      -> başka kayıtlara bakmayı gerektirenler: kullanıcı zaten organizatör mü,
///                                     bekleyen başvurusu var mı
/// </summary>
public class OrganizerApplicationService
{
    private readonly IOrganizerApplicationRepository _applicationRepo;
    private readonly IUserRepository _userRepo;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public OrganizerApplicationService(IOrganizerApplicationRepository applicationRepo, IUserRepository userRepo,
        ICurrentUserService currentUser, IUnitOfWork unitOfWork, IMapper mapper)
    {
        _applicationRepo = applicationRepo;
        _userRepo = userRepo;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    // ---------- Kullanıcı tarafı ----------

    public async Task<OrganizerApplicationResponseDto> ApplyAsync(CreateOrganizerApplicationDto dto)
    {
        var user = await GetCurrentUserAsync();

        // Organizer ve Admin zaten etkinlik düzenleyebiliyor, başvurmalarına gerek yok
        if (user.Role != UserRole.User)
            throw new InvalidApplicationException("Zaten organizatör yetkiniz var.");

        if (await _applicationRepo.HasPendingAsync(user.Id))
            throw new InvalidApplicationException("İnceleme bekleyen bir başvurunuz zaten var.");

        var application = OrganizerApplication.Create(user.Id, dto.OrganizationName, dto.PhoneNumber, dto.Description);

        await _applicationRepo.AddAsync(application);
        await _unitOfWork.SaveChangesAsync();

        // user bu istekte zaten yüklü (takip ediliyor), EF application.User'ı kendiliğinden bağlıyor;
        // bu yüzden UserEmail cevaba dolu geliyor
        return _mapper.Map<OrganizerApplicationResponseDto>(application);
    }

    // Kullanıcının en son başvurusu; hiç başvurmadıysa null (controller 204 No Content döner)
    public async Task<OrganizerApplicationResponseDto?> GetMineAsync()
    {
        var user = await GetCurrentUserAsync();
        var application = await _applicationRepo.GetLatestByUserIdAsync(user.Id);
        return application is null ? null : _mapper.Map<OrganizerApplicationResponseDto>(application);
    }

    // ---------- Admin tarafı ----------

    public async Task<IEnumerable<OrganizerApplicationResponseDto>> GetAllAsync(ApplicationStatus? status)
    {
        var applications = await _applicationRepo.GetAllWithUserAsync(status);
        return _mapper.Map<IEnumerable<OrganizerApplicationResponseDto>>(applications);
    }

    public async Task<OrganizerApplicationResponseDto> ApproveAsync(int id)
    {
        var application = await GetApplicationAsync(id);

        application.Approve();             // sadece bekleyen başvuru onaylanabilir (entity kontrol ediyor)
        application.User.PromoteToOrganizer();

        // Başvuru ve kullanıcı aynı SaveChanges'ta kaydedilir: ya ikisi birden ya hiçbiri.
        // (Başvuru "onaylandı" görünüp rolün değişmemesi gibi yarım bir durum oluşamaz.)
        await _applicationRepo.UpdateAsync(application);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<OrganizerApplicationResponseDto>(application);
    }

    public async Task<OrganizerApplicationResponseDto> RejectAsync(int id, RejectOrganizerApplicationDto dto)
    {
        var application = await GetApplicationAsync(id);

        application.Reject(dto.Note);

        await _applicationRepo.UpdateAsync(application);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<OrganizerApplicationResponseDto>(application);
    }

    // ---------- Yardımcılar ----------

    // Token'daki kullanıcıyı veritabanından getirir. Token geçerli ama kullanıcı silinmişse 401.
    private async Task<User> GetCurrentUserAsync()
        => await _userRepo.GetByIdAsync(_currentUser.Id)
           ?? throw new UnauthorizedAccessException("Kullanıcı bulunamadı, lütfen tekrar giriş yapın.");

    private async Task<OrganizerApplication> GetApplicationAsync(int id)
        => await _applicationRepo.GetByIdWithUserAsync(id)
           ?? throw new KeyNotFoundException("Başvuru bulunamadı.");
}
