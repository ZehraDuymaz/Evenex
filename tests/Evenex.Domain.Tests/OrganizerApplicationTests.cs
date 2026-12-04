using Evenex.Domain.Entities;
using Evenex.Domain.Enums;
using Evenex.Domain.Exceptions;

namespace Evenex.Domain.Tests;

/// <summary>
/// Organizatör başvurusu kuralları: form doğrulama, onay/red geçişleri ve rol yükseltme.
/// </summary>
public class OrganizerApplicationTests
{
    private static OrganizerApplication NewApplication()
        => OrganizerApplication.Create(userId: 1, "Konser Ltd.", "05551234567", "Rock konserleri düzenliyoruz.");

    [Fact]
    public void Create_StartsAsPending_AndTrimsFields()
    {
        var app = OrganizerApplication.Create(1, "  Konser Ltd.  ", " 0555 ", " açıklama ");

        Assert.Equal(ApplicationStatus.Pending, app.Status);
        Assert.Equal("Konser Ltd.", app.OrganizationName);
        Assert.Null(app.ReviewedDate);
    }

    [Theory]
    [InlineData("", "0555", "açıklama")]
    [InlineData("Ltd", " ", "açıklama")]
    [InlineData("Ltd", "0555", "")]
    public void Create_WithEmptyField_Throws(string name, string phone, string description)
    {
        Assert.Throws<ArgumentException>(() => OrganizerApplication.Create(1, name, phone, description));
    }

    [Fact]
    public void Approve_SetsApprovedAndReviewDate()
    {
        var app = NewApplication();

        app.Approve();

        Assert.Equal(ApplicationStatus.Approved, app.Status);
        Assert.NotNull(app.ReviewedDate);
    }

    [Fact]
    public void Reject_RequiresNote_AndStoresIt()
    {
        var app = NewApplication();

        Assert.Throws<ArgumentException>(() => app.Reject("  "));
        Assert.Equal(ApplicationStatus.Pending, app.Status); // hata olunca durum değişmemeli

        app.Reject("Eksik bilgi");
        Assert.Equal(ApplicationStatus.Rejected, app.Status);
        Assert.Equal("Eksik bilgi", app.ReviewNote);
    }

    [Fact]
    public void DecidedApplication_CannotBeDecidedAgain()
    {
        var approved = NewApplication();
        approved.Approve();
        var rejected = NewApplication();
        rejected.Reject("Hayır");

        Assert.Throws<InvalidApplicationException>(() => approved.Approve());
        Assert.Throws<InvalidApplicationException>(() => approved.Reject("x"));
        Assert.Throws<InvalidApplicationException>(() => rejected.Approve());
    }

    [Fact]
    public void PromoteToOrganizer_OnlyUpgradesNormalUsers()
    {
        var user = new User { Role = UserRole.User };
        var admin = new User { Role = UserRole.Admin };

        user.PromoteToOrganizer();
        admin.PromoteToOrganizer();

        Assert.Equal(UserRole.Organizer, user.Role);
        Assert.Equal(UserRole.Admin, admin.Role); // Admin'in rolü düşürülmez
    }
}
