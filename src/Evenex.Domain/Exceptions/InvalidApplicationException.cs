namespace Evenex.Domain.Exceptions;

/// <summary>
/// Organizatör başvurusu kurallarından biri çiğnendiğinde fırlatılır:
/// zaten organizatörsün, bekleyen başvurun var, sonuçlanmış başvuruya tekrar karar verilmeye çalışıldı...
/// DomainException'dan türediği için 409 Conflict döner.
/// </summary>
public class InvalidApplicationException : DomainException
{
    public InvalidApplicationException(string message) : base(message) { }
}
