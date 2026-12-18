namespace Evenex.Domain.Exceptions;

/// <summary>
/// Yaklaşan etkinliği olan bir mekân silinmeye çalışıldığında fırlatılır (409 Conflict).
/// Bir mekânda başka organizatörler de etkinlik açabildiği için bu kural önemli:
/// mekân sahibi, başkasının etkinliğini mekânsız bırakamasın.
/// </summary>
public class VenueInUseException : DomainException
{
    public VenueInUseException() : base("Bu mekanda yaklaşan etkinlikler var, mekan silinemez.") { }
}
