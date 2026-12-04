using Evenex.Common.Dtos;
using Evenex.Domain.Enums;

namespace Evenex.Application.OrganizerApplications;

// Başvuru formu. UserId yok: başvuran, token'daki kullanıcıdır (başkası adına başvurulamaz).
public record CreateOrganizerApplicationDto(string OrganizationName, string PhoneNumber, string Description);

// Admin reddederken sebep yazar; kullanıcı başvuru sayfasında bunu görür
public record RejectOrganizerApplicationDto(string Note);

// Kendi id'si BaseDto'da (hash'li). UserEmail: AutoMapper "flattening" ile application.User.Email'den
// kendiliğinden dolar (isim User + Email olduğu için ayrıca kural yazmaya gerek yok).
public record OrganizerApplicationResponseDto : BaseDto
{
    public string UserEmail { get; init; } = default!;
    public string OrganizationName { get; init; } = default!;
    public string PhoneNumber { get; init; } = default!;
    public string Description { get; init; } = default!;
    public ApplicationStatus Status { get; init; }
    public DateTime CreatedDate { get; init; }
    public DateTime? ReviewedDate { get; init; }
    public string? ReviewNote { get; init; }
}
