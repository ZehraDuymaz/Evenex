using Evenex.Application.Abstractions;
using Evenex.Application.Common;
using Evenex.Domain.Entities;
using Evenex.Domain.Exceptions;

namespace Evenex.Application.Tests.Common;

/// <summary>
/// Sahiplik kuralları: kaydı sadece sahibi ve Admin yönetir; taslağı da sadece onlar görür.
/// </summary>
public class OwnershipTests
{
    // Sahte "giriş yapmış kullanıcı": kim olduğunu testte biz seçiyoruz
    private record FakeUser(int Id, params string[] RoleList) : ICurrentUserService
    {
        public string Email => "";
        public IReadOnlyCollection<string> Roles => RoleList;
        public IReadOnlyCollection<string> Permissions => [];
        public bool IsAuthenticated => Id > 0;
        public string IpAddress => "";
    }

    private static readonly FakeUser Owner = new(5, "Organizer");
    private static readonly FakeUser OtherOrganizer = new(6, "Organizer");
    private static readonly FakeUser Admin = new(1, "Admin");
    private static readonly FakeUser Anonymous = new(0);

    private static Event OwnedEvent() => new()
    {
        OrganizerId = 5, Title = "Konser", Description = "x", EventDate = DateTime.UtcNow.AddDays(10)
    };

    [Fact]
    public void OwnerAndAdmin_CanManage_OthersGetForbidden()
    {
        var venue = new Venue { OrganizerId = 5 };

        Owner.EnsureCanManage(venue); // hata fırlatmamalı
        Admin.EnsureCanManage(venue);
        Assert.Throws<ForbiddenAccessException>(() => OtherOrganizer.EnsureCanManage(venue));
        Assert.Throws<ForbiddenAccessException>(() => Anonymous.EnsureCanManage(venue));
    }

    [Fact]
    public void Draft_IsVisibleOnlyToOwnerAndAdmin()
    {
        var draft = OwnedEvent();

        Assert.True(Owner.CanView(draft));
        Assert.True(Admin.CanView(draft));
        Assert.False(OtherOrganizer.CanView(draft));
        Assert.False(Anonymous.CanView(draft));
    }

    [Fact]
    public void Published_IsVisibleToEveryone()
    {
        var ev = OwnedEvent();
        ev.Publish(activeSectionCount: 1);

        Assert.True(Anonymous.CanView(ev));
    }

    [Fact]
    public void OwnerFilter_IsNullOnlyForAdmin()
    {
        Assert.Null(Admin.OwnerFilter());
        Assert.Equal(5, Owner.OwnerFilter());
    }
}
