using Evenex.Domain.Common;

namespace Evenex.Domain.Entities;

/// <summary>
/// Fiziksel mekân. Bir veya daha fazla Section'a sahip olabilir.
/// Mekânı sadece sahibi (ve Admin) düzenler, ama her organizatör burada etkinlik açabilir.
/// </summary>
public class Venue : BaseEntity, IOwnedEntity
{
    // Kaydın sahibi. Oluşturulurken token'daki kullanıcıdan alınır (istekten ASLA, yoksa başkası adına
    // kayıt açılabilirdi) ve bir daha değişmez.
    public int OrganizerId { get; set; }
    public User Organizer { get; set; } = default!;

    public string Name { get; set; } = default!;
    public string Address { get; set; } = default!;

    public ICollection<Section> Sections { get; set; } = new List<Section>();
}
