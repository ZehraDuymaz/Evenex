using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Evenex.Infrastructure.Auth;

/// <summary>
/// JWT authentication ayarlarını tek bir yerde toplayan extension method.
/// Program.cs'te sadece <c>builder.Services.AddJwtAuthentication(...)</c> yazılarak çağrılır.
/// </summary>
public static class JwtConfigurations
{
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services, IConfiguration configuration
    )
    {
        // RS256 (asimetrik) imzalama: token private key ile imzalanır, public key ile doğrulanır.
        // Anahtar ayarlardan okunuyor (bkz. JwtSigningKey), yani her açılışta aynı: API yeniden başlasa da
        // daha önce verilmiş token'lar süreleri dolana kadar geçerli kalır.
        using var rsa = JwtSigningKey.Load(configuration);
        // ExportParameters(false) = sadece public kısım, (true) = private kısım da dahil.
        // Değerler kopyalandığı için rsa nesnesi metot bitince kapatılabilir (using).
        var publicKey = new RsaSecurityKey(rsa.ExportParameters(false));
        var privateKey = new RsaSecurityKey(rsa.ExportParameters(true));

        // JwtTokenGenerator imzalamak için private key'e ihtiyaç duyuyor, DI üzerinden veriyoruz.
        services.AddSingleton(privateKey);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                // Buradaki key'ler JwtTokenGenerator'ın kullandığı key'lerle (Jwt:Issuer, Jwt:Audience)
                // birebir aynı olmak zorunda. Farklı olursa token üretilir ama hiçbir istekte kabul edilmez.
                ValidIssuer = configuration["Jwt:Issuer"],
                ValidAudience = configuration["Jwt:Audience"],
                IssuerSigningKey = publicKey
            };
        });
        return services;
    }
}
