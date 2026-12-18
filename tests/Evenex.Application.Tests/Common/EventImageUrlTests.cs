using Evenex.Application.Events;

namespace Evenex.Application.Tests.Common;

/// <summary>Görsel adresi isteğe bağlı, ama verilirse gerçek bir web adresi olmalı.</summary>
public class EventImageUrlTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Empty_BecomesNull(string? url) => Assert.Null(EventImageUrl.Normalize(url));

    [Fact]
    public void ValidUrl_IsTrimmedAndKept()
        => Assert.Equal("https://site.com/a.jpg?w=10", EventImageUrl.Normalize(" https://site.com/a.jpg?w=10 "));

    [Theory]
    [InlineData("resim.jpg")]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///etc/passwd")]
    public void NotAWebAddress_IsRejected(string url)
        => Assert.Throws<ArgumentException>(() => EventImageUrl.Normalize(url));

    [Fact]
    public void TooLong_IsRejected()
        => Assert.Throws<ArgumentException>(() => EventImageUrl.Normalize("https://site.com/" + new string('a', 500)));
}
