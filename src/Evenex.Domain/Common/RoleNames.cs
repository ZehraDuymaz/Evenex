using Evenex.Domain.Enums;

namespace Evenex.Domain.Common;

/// <summary>
/// [Authorize(Roles = "...")] içine yazılacak rol adları. Attribute'lar sadece sabit (const) metin kabul eder,
/// o yüzden enum'ı doğrudan veremiyoruz; nameof ile enum'dan türetiyoruz ki "Organzier" gibi bir yazım hatası
/// derleme hatası olsun ve enum'daki isim değişirse burası da kendiliğinden değişsin.
/// JWT'deki role claim'i de aynı isimleri taşıyor (user.Role.ToString()).
/// </summary>
public static class RoleNames
{
    public const string Admin = nameof(UserRole.Admin);
    public const string Organizer = nameof(UserRole.Organizer);

    // Virgül = "bunlardan herhangi biri yeterli". Mekan/etkinlik yönetimi bu ikisine açık.
    public const string OrganizerOrAdmin = Organizer + "," + Admin;
}
