using HashidsNet;
using Evenex.Application.Abstractions;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Evenex.Infrastructure.Auth;

/// <summary>
/// ICurrentUserService'in gerçek implementasyonu. Authentication middleware token'ı doğruladıktan sonra
/// claim'leri HttpContext.User'a koyar; bu sınıf da oradan okur.
/// Token yoksa / geçersizse tüm değerler boş döner (Id = 0, Email = "").
/// </summary>
public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IHashids _hashids;
    public CurrentUserService (IHttpContextAccessor httpContextAccessor, IHashids hashids)
    {
        _httpContextAccessor = httpContextAccessor;
        _hashids = hashids;
    }
    public int Id
    {
        get
        {
            // Token'daki id hash'li ("wk1JaEWX"), önce gerçek int id'ye çözüyoruz
            var idClaim = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(idClaim)) return 0;
            var decoded = _hashids.Decode(idClaim);
            if (decoded.Length > 0) return decoded[0];
            return 0;
        }
    }    
    public string Email => _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

    public IReadOnlyCollection<string> Roles =>
        _httpContextAccessor.HttpContext?.User
            .FindAll(ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList() ?? [];

    public IReadOnlyCollection<string> Permissions =>
        _httpContextAccessor.HttpContext?.User
            .FindAll("permission")
            .Select(c => c.Value)
            .ToList() ?? [];

    public bool IsAuthenticated =>
        _httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated ?? false;

    // Bağlantının geldiği IP. HTTP isteği dışında (örn. testte) HttpContext yoksa "unknown".
    // Hem IPv4 ("85.34.12.7") hem IPv6 ("2a02:4e0::1") gelebilir, ikisi de geçerli ve kolon (nvarchar) ikisini de alır.
    // Yerelde "127.0.0.1" ve "::1" ikisi de "bu bilgisayar" demek (IPv4 ve IPv6 loopback).
    public string IpAddress
    {
        get
        {
            var ip = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress;
            if (ip is null) return "unknown";

            // Sunucu IPv6 dinlerken IPv4 bir istemci "::ffff:85.34.12.7" gibi IPv6 kılığında görünebilir.
            // Aynı kişi iki farklı yazımla kaydedilmesin diye bunu düz IPv4'e çeviriyoruz: "85.34.12.7".
            if (ip.IsIPv4MappedToIPv6)
                ip = ip.MapToIPv4();

            return ip.ToString();
        }
    }
}