namespace Evenex.Domain.Common;

/// <summary>
/// "Bu kaydın bir sahibi var" sözleşmesi (Venue ve Event). Ortak interface sayesinde
/// "sahibi mi?" kontrolü her entity için ayrı ayrı değil, bir kere yazılıyor (bkz. OwnershipExtensions).
///
/// Neden CreatedUser yetmiyor? O bir audit alanı: geçmişe not düşülen bir metin (email), gerçek bir bağ değil.
/// OrganizerId ise Users tablosuna foreign key; email değişse bile sahip aynı kalır.
/// </summary>
public interface IOwnedEntity
{
    int OrganizerId { get; }
}
