namespace Evenex.Domain.Exceptions;

/// <summary>
/// Kullanıcı giriş yapmış ve rolü uygun, ama kayıt başkasına ait. GlobalExceptionHandler bunu 403 Forbidden yapar.
///   401 = "kim olduğunu bilmiyorum"          (token yok)
///   403 = "kim olduğunu biliyorum ama olmaz" (başkasının kaydı)
/// Bilerek DomainException'dan türemiyor, yoksa 409 dönerdi.
/// </summary>
public class ForbiddenAccessException : Exception
{
    public ForbiddenAccessException(string message) : base(message) { }
}
