using Evenex.Application.Abstractions;
using Evenex.Domain.Entities;
using Evenex.Domain.Enums;
using Evenex.Domain.Repositories;

namespace Evenex.Application.Auth;

/// <summary>
/// Kayıt (register) ve giriş (login) işlemleri. İkisi de başarılı olursa kullanıcıya bir JWT döner;
/// frontend sonraki isteklerde bu token'ı "Authorization: Bearer ..." header'ı ile gönderir.
/// </summary>
public class AuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;

    public AuthService(
        IUserRepository userRepo,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser
    )
    {
        _userRepo = userRepo;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var existing = await _userRepo.GetByEmailAsync(request.Email);
        
        // email kayıtlıysa hata ver
        if (existing is not null)
        {
            throw new InvalidOperationException("Bu email zaten kayıtlı. Giriş yapmayı deneyiniz.");
        } 
        
        // email kayıtlı değilse yeni user oluştur
        var user = new User
        {
            Email = request.Email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = UserRole.User,
            // Kullanıcı kendi kendini kaydediyor, yani oluşturan da kendisi. Bunu elle veriyoruz çünkü
            // kayıt anında henüz token yok; AuditInterceptor dolu olan CreatedUser'ı ezmiyor.
            // CreatedDate ve CreatedIP (artık gerçek IP) AuditInterceptor tarafından otomatik dolduruluyor.
            CreatedUser = request.Email
        };

        // user ekle 
        await _userRepo.AddAsync(user);
        
        // efcore ile veritabanına kaydet
        await _unitOfWork.SaveChangesAsync();

        var token = _jwtTokenGenerator.GenerateToken(user);
        return new AuthResponse(token, user.Email, user.Role.ToString());
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        // Güvenlik: "email yanlış" ve "şifre yanlış" için AYNI mesajı veriyoruz.
        // Farklı mesaj verirsek saldırgan hangi email'lerin sistemde kayıtlı olduğunu öğrenebilir.
        const string invalidCredentials = "Email veya şifre hatalı.";

        var user = await _userRepo.GetByEmailAsync(request.Email) ?? throw new UnauthorizedAccessException(invalidCredentials);
        
        // Şifreyi asla düz metin karşılaştırmıyoruz; BCrypt girilen şifreyi hash'leyip kayıtlı hash ile kıyaslar
        if (!_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException(invalidCredentials);
        }

        var token = _jwtTokenGenerator.GenerateToken(user);
        return new AuthResponse(token, user.Email, user.Role.ToString());
    }

    /// <summary>
    /// Giriş yapmış kullanıcıya, veritabanındaki GÜNCEL bilgileriyle yeni bir token verir.
    /// Neden lazım: rol token'ın içine yazılı. Başvurusu onaylanan kullanıcının elindeki eski token hâlâ
    /// "User" diyor; çıkış-giriş yapmadan yeni rolünü (Organizer) alabilsin diye frontend bunu çağırır.
    /// </summary>
    public async Task<AuthResponse> RefreshAsync()
    {
        var user = await _userRepo.GetByIdAsync(_currentUser.Id)
                   ?? throw new UnauthorizedAccessException("Kullanıcı bulunamadı, lütfen tekrar giriş yapın.");

        var token = _jwtTokenGenerator.GenerateToken(user);
        return new AuthResponse(token, user.Email, user.Role.ToString());
    }
}
