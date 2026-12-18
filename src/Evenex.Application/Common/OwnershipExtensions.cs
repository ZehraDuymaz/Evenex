using Evenex.Application.Abstractions;
using Evenex.Domain.Common;
using Evenex.Domain.Entities;
using Evenex.Domain.Enums;
using Evenex.Domain.Exceptions;

namespace Evenex.Application.Common;

/// <summary>
/// "Bu kayıt senin mi?" kontrolü tek yerde. [Authorize(Roles)] "ne yapabilirsin"e bakar (rol),
/// burası "kimin kaydı"na bakar (sahiplik). İkisi birlikte tam koruma sağlar.
///
/// this ICurrentUserService: extension metot. Servislerde _currentUser.EnsureCanManage(venue) diye okunur.
/// </summary>
public static class OwnershipExtensions
{
    public static bool IsAdmin(this ICurrentUserService user) => user.Roles.Contains(RoleNames.Admin);

    // Sahibi ya da Admin. Giriş yapılmamışsa Id = 0 gelir; hiçbir kaydın sahibi 0 olmadığı için sonuç false.
    public static bool CanManage(this ICurrentUserService user, IOwnedEntity entity)
        => user.IsAdmin() || entity.OrganizerId == user.Id;

    // Yazma işlemlerinden önce çağrılır; sahibi değilse 403
    public static void EnsureCanManage(this ICurrentUserService user, IOwnedEntity entity)
    {
        if (!user.CanManage(entity))
            throw new ForbiddenAccessException("Bu kayıt başka bir organizatöre ait.");
    }

    // Taslak henüz kimseye duyurulmadı: sadece sahibi ve Admin görebilir. Diğer durumlar herkese açık.
    public static bool CanView(this ICurrentUserService user, Event ev)
        => ev.Status != EventStatus.Draft || user.CanManage(ev);

    // "Benim kayıtlarım" listeleri için sahip filtresi: Admin'de null (= filtre yok, hepsini gör)
    public static int? OwnerFilter(this ICurrentUserService user) => user.IsAdmin() ? null : user.Id;
}
