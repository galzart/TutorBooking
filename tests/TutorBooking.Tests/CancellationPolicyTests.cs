using Xunit;
using TutorBooking.Web.Models;
using TutorBooking.Web.Services;
namespace TutorBooking.Tests;

public class CancellationPolicyTests
{
    private static readonly DateTime Now = new(2026, 11, 11, 12, 0, 0);
    private static Booking B(TimeSpan fromNow, BookingStatus st = BookingStatus.Confirmed) =>
        new() { Status = st, Slot = new Slot { Start = Now + fromNow } };

    [Fact] public void Standard_MoreThan24h_Allowed() =>
        Assert.True(new StandardCancellationPolicy().CanCancel(B(TimeSpan.FromHours(30)), Now, out _));

    [Fact] public void Standard_LessThan24h_Denied()
    {
        Assert.False(new StandardCancellationPolicy().CanCancel(B(TimeSpan.FromHours(5)), Now, out var reason));
        Assert.NotNull(reason);
    }

    [Fact] public void Standard_NotConfirmed_Denied() =>
        Assert.False(new StandardCancellationPolicy().CanCancel(B(TimeSpan.FromDays(3), BookingStatus.Cancelled), Now, out _));

    [Fact] public void Flexible_5h_Allowed_ButStandard_Denied()
    {
        var b = B(TimeSpan.FromHours(5));
        Assert.True(new FlexibleCancellationPolicy().CanCancel(b, Now, out _));
        Assert.False(new StandardCancellationPolicy().CanCancel(b, Now, out _));
    }
}
