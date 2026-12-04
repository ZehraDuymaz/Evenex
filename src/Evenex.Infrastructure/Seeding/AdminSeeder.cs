using Evenex.Domain.Entities;
using Evenex.Domain.Enums;
using Evenex.Application.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Evenex.Infrastructure.Seeding;

/// <summary>
/// İlk Admin'i oluşturur. Tavuk-yumurta problemi: başvuruları Admin onaylıyor, ama ilk Admin'i kim onaylayacak?
/// Cevap: uygulama açılırken ayarlardan (user-secrets) okunan email/şifre ile otomatik oluşturulur.
///
/// Şifre koda ASLA yazılmaz; user-secrets'ta durur:
///   dotnet user-secrets set "Admin:Email" "admin@evenex.com" --project src/Evenex.Api
///   dotnet user-secrets set "Admin:Password" "..." --project src/Evenex.Api
/// Ayar yoksa hiçbir şey yapmaz (uygulama yine açılır, sadece uyarı loglanır).
/// </summary>
public static class AdminSeeder
{
    public static async Task SeedAdminAsync(IServiceProvider services)
    {
        // Program.cs'te istek dışındayız, scoped servisler (DbContext) için kendimiz bir scope açıyoruz
        using var scope = services.CreateScope();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminSeeder");

        var email = config["Admin:Email"];
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Admin:Email / Admin:Password ayarlı değil, ilk Admin oluşturulmadı.");
            return;
        }

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null)
        {
            // Yoksa yeni Admin kullanıcısı oluştur. CreatedUser'ı elle veriyoruz: istek yok, giriş yapmış kimse yok.
            // CreatedDate / CreatedIP'yi AuditInterceptor dolduruyor (IP "unknown" olur, doğru: istekten gelmedi).
            db.Users.Add(new User
            {
                Email = email,
                PasswordHash = hasher.Hash(password),
                Role = UserRole.Admin,
                CreatedUser = "system"
            });
            logger.LogInformation("İlk Admin oluşturuldu: {Email}", email);
        }
        else if (user.Role != UserRole.Admin)
        {
            // Bu email ile zaten kayıtlı biri varsa onu Admin yap (şifresine dokunmuyoruz)
            user.Role = UserRole.Admin;
            logger.LogInformation("{Email} Admin yapıldı.", email);
        }
        else
        {
            return; // Zaten Admin, yapacak bir şey yok
        }

        await db.SaveChangesAsync();
    }
}
